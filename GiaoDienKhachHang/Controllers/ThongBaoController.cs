using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class ThongBaoController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public ThongBaoController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> Index(string? loc)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem hộp thư thông báo và biên lai vé của bạn!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Index), "ThongBao") });
            }

            var notifications = (await _gateway.GetThongBaosByNguoiDungAsync(maNguoiDung.Value))
                .Where(tb => tb.MaNguoiDung == maNguoiDung.Value)
                .ToList();

            if (loc == "chuadoc")
            {
                notifications = notifications.Where(tb => !tb.DaDoc).ToList();
            }
            else if (loc == "dadoc")
            {
                notifications = notifications.Where(tb => tb.DaDoc).ToList();
            }

            ViewBag.Loc = loc ?? "tatca";
            return View(notifications.OrderByDescending(tb => tb.NgayGui).ToList());
        }

        public async Task<IActionResult> ChiTiet(int id)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(ChiTiet), "ThongBao", new { id }) });
            }

            var item = await _gateway.GetThongBaoByIdAsync(id);
            if (item == null || item.MaNguoiDung != maNguoiDung.Value)
            {
                TempData["Error"] = "Không tìm thấy thông báo hoặc bạn không có quyền xem thông báo của người khác.";
                return RedirectToAction(nameof(Index));
            }

            if (!item.DaDoc)
            {
                await _gateway.DanhDauDaDocAsync(id);
                item.DaDoc = true;
            }

            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DanhDauDaDoc(int id)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue) return RedirectToAction("DangNhap", "TaiKhoan");

            var item = await _gateway.GetThongBaoByIdAsync(id);
            if (item != null && item.MaNguoiDung == maNguoiDung.Value)
            {
                await _gateway.DanhDauDaDocAsync(id);
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DanhDauTatCaDaDoc()
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue) return RedirectToAction("DangNhap", "TaiKhoan");

            await _gateway.DanhDauTatCaDaDocAsync(maNguoiDung.Value);
            TempData["Success"] = "Đã đánh dấu tất cả thông báo của bạn là đã đọc!";
            return RedirectToAction(nameof(Index));
        }
    }
}
