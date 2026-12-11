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
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để thanh toán đơn đặt vé!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Index), "ThanhToan", new { maDatVe }) });
            }

            var datVe = await _gateway.GetDatVeByIdAsync(maDatVe);
            if (datVe == null || datVe.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["Error"] = "Không tìm thấy đơn đặt vé hoặc bạn không có quyền xem thông tin vé của người khác.";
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

            return View("ThanhToan", datVe);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XuLyThanhToan(int maDatVe, string phuongThuc)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để thực hiện thanh toán!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Index), "ThanhToan", new { maDatVe }) });
            }

            var datVe = await _gateway.GetDatVeByIdAsync(maDatVe);
            if (datVe == null || datVe.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["Error"] = "Không tìm thấy đơn đặt vé hoặc bạn không có quyền thanh toán đơn của người khác.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            if (datVe.TrangThai == "DaThanhToan")
            {
                TempData["Error"] = "Đơn đặt vé này đã hoàn tất thanh toán trước đó.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            string phuongThucChuan = string.IsNullOrWhiteSpace(phuongThuc) ? "VNPAY" : phuongThuc;

            var ttResult = await _gateway.TaoGiaoDichThanhToanAsync(maDatVe, phuongThucChuan);
            if (!ttResult.Success || ttResult.Data == null)
            {
                TempData["Error"] = ttResult.ErrorMessage ?? "Xử lý thanh toán thất bại.";
                return RedirectToAction(nameof(Index), new { maDatVe });
            }

            // Lưu ý kiến trúc gRPC: Khi DichVuThanhToan (Node.js :6087) xử lý giao dịch thành công,
            // chính DichVuThanhToan đã trực tiếp gọi gRPC Liên dịch vụ sang DichVuDatVe (C# :6086)
            // để chốt đơn + khóa ghế DaDat (qua Python :6053) + phát hành Vé điện tử QR,
            // đồng thời gọi gRPC sang DichVuThongBao (Node.js :6089) để gửi thông báo hộp thư!
            return RedirectToAction(nameof(ThanhCong), new { id = ttResult.Data.MaThanhToan });
        }

        [HttpGet]
        public async Task<IActionResult> ThanhCong(int id)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem thông tin thanh toán vé!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(ThanhCong), "ThanhToan", new { id }) });
            }

            var thanhToan = await _gateway.GetThanhToanByIdAsync(id);
            if (thanhToan == null) return NotFound();

            thanhToan.DatVe = await _gateway.GetDatVeByIdAsync(thanhToan.MaDatVe);
            if (thanhToan.DatVe == null || thanhToan.DatVe.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["Error"] = "Bạn chỉ được xem thông tin hóa đơn và vé của chính mình.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            return View(thanhToan);
        }
    }
}
