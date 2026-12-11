using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class VeDienTuController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public VeDienTuController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> DonDatVe(int maDatVe)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem vé điện tử của bạn!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(DonDatVe), "VeDienTu", new { maDatVe }) });
            }

            var datVe = await _gateway.GetDatVeByIdAsync(maDatVe);
            if (datVe == null || datVe.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["Error"] = "Bạn chỉ được phép xem thông tin vé điện tử thuộc tài khoản của chính mình.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            var tickets = await _gateway.GetVeByDatVeIdAsync(maDatVe);
            if (tickets.Count < datVe.ChiTietDatVes.Count)
            {
                await _gateway.PhatHanhVeAsync(maDatVe);
                tickets = await _gateway.GetVeByDatVeIdAsync(maDatVe);
            }

            var ticketByChiTiet = tickets.ToDictionary(v => v.MaChiTiet, v => v);
            foreach (var ct in datVe.ChiTietDatVes)
            {
                if (ticketByChiTiet.TryGetValue(ct.MaChiTiet, out var ve))
                {
                    ct.VeDienTu = ve;
                }
            }

            return View(datVe);
        }

        public async Task<IActionResult> ChiTiet(int id)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem thẻ vé điện tử của bạn!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(ChiTiet), "VeDienTu", new { id }) });
            }

            var ve = await _gateway.GetVeByIdAsync(id);
            if (ve == null || ve.ChiTietDatVe == null)
            {
                TempData["Error"] = "Không tìm thấy vé điện tử.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            // Kiểm tra chủ sở hữu đơn đặt vé của thẻ vé điện tử này
            var datVe = await _gateway.GetDatVeByIdAsync(ve.ChiTietDatVe.MaDatVe);
            if (datVe == null || datVe.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["Error"] = "Bạn chỉ được phép xem thẻ vé điện tử của chính mình, không được xem vé của người khác.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            return View(ve);
        }
    }
}
