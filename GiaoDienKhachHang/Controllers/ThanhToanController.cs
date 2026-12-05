using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class ThanhToanController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public ThanhToanController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int maDatVe)
        {
            var datVe = await _gateway.GetDatVeByIdAsync(maDatVe);
            if (datVe == null)
            {
                TempData["Error"] = "Không tìm thấy đơn đặt vé cần thanh toán.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            if (datVe.TrangThai == "DaThanhToan")
            {
                var existingTT = await _gateway.GetThanhToanByDatVeIdAsync(maDatVe);
                if (existingTT != null && existingTT.TrangThai == "ThanhCong")
                {
                    return RedirectToAction(nameof(ThanhCong), new { id = existingTT.MaThanhToan });
                }
            }

            if (datVe.TrangThai == "DaHuy" || datVe.TrangThai == "HetHan")
            {
                TempData["Error"] = "Đơn đặt vé này đã bị hủy hoặc hết hạn thời gian giữ chỗ.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            return View(datVe);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XuLyThanhToan(int maDatVe, string phuongThuc)
        {
            var datVe = await _gateway.GetDatVeByIdAsync(maDatVe);
            if (datVe == null)
            {
                TempData["Error"] = "Không tìm thấy đơn đặt vé.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            if (datVe.TrangThai == "DaThanhToan")
            {
                TempData["Error"] = "Đơn đặt vé này đã hoàn tất thanh toán trước đó.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            string phuongThucChuan = string.IsNullOrWhiteSpace(phuongThuc) ? "VNPAY" : phuongThuc;

            // 1. Gọi Dịch vụ Thanh toán tạo giao dịch & cập nhật trạng thái đơn/ghế
            var ttResult = await _gateway.TaoGiaoDichThanhToanAsync(maDatVe, phuongThucChuan);
            if (!ttResult.Success || ttResult.Data == null)
            {
                TempData["Error"] = ttResult.ErrorMessage ?? "Xử lý thanh toán thất bại.";
                return RedirectToAction(nameof(Index), new { maDatVe });
            }

            // 2. Gọi Dịch vụ Vé điện tử phát hành vé & mã QR
            await _gateway.PhatHanhVeAsync(maDatVe);

            // 3. Gọi Dịch vụ Thông báo gửi biên lai cho khách hàng
            await _gateway.GuiThongBaoAsync(
                datVe.MaNguoiDung,
                $"Đặt vé thành công đơn #{datVe.MaDatVe}!",
                $"Giao dịch thanh toán {datVe.TongTien:N0} đ thành công qua {phuongThucChuan}. Vé điện tử và mã QR đã được tạo sẵn trong mục Vé Điện Tử. Chúc quý khách xem phim vui vẻ!");

            return RedirectToAction(nameof(ThanhCong), new { id = ttResult.Data.MaThanhToan });
        }

        [HttpGet]
        public async Task<IActionResult> ThanhCong(int id)
        {
            var thanhToan = await _gateway.GetThanhToanByIdAsync(id);
            if (thanhToan == null) return NotFound();

            thanhToan.DatVe = await _gateway.GetDatVeByIdAsync(thanhToan.MaDatVe);
            return View(thanhToan);
        }
    }
}
