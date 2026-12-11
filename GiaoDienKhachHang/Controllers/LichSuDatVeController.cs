using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class LichSuDatVeController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public LichSuDatVeController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> Index()
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem lịch sử các vé đã đặt của bạn!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Index), "LichSuDatVe") });
            }

            var donDatVes = await _gateway.GetDatVesByNguoiDungAsync(maNguoiDung.Value);
            // Lọc kép theo MaNguoiDung trong phiên đăng nhập để đảm bảo tuyệt đối chỉ thấy vé của chính mình
            var ownOrders = donDatVes
                .Where(dv => dv.MaNguoiDung == maNguoiDung.Value)
                .OrderByDescending(dv => dv.NgayDat)
                .ToList();

            return View(ownOrders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyDon(int id)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập để quản lý đơn đặt vé!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Index), "LichSuDatVe") });
            }

            var datVe = await _gateway.GetDatVeByIdAsync(id);
            if (datVe == null || datVe.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["Error"] = "Không tìm thấy đơn đặt vé hoặc bạn không có quyền thao tác trên vé của người khác.";
                return RedirectToAction(nameof(Index));
            }

            if (datVe.TrangThai != "ChoThanhToan")
            {
                TempData["Error"] = "Chỉ có thể hủy đơn đặt vé đang ở trạng thái 'Chờ thanh toán'.";
                return RedirectToAction(nameof(Index));
            }

            var res = await _gateway.HuyDonDatVeAsync(id);
            if (!res.Success)
            {
                TempData["Error"] = res.ErrorMessage ?? "Không thể hủy đơn đặt vé.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"Đã hủy thành công đơn đặt vé #{id} và giải phóng ghế.";
            return RedirectToAction(nameof(Index));
        }
    }
}
