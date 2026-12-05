using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Models;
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

        // GET: /ThongBao
        public async Task<IActionResult> Index(string? loc, string? email)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            List<ThongBao> notifications;

            if (maNguoiDung.HasValue)
            {
                notifications = await _gateway.GetThongBaosByNguoiDungAsync(maNguoiDung.Value);
            }
            else if (!string.IsNullOrWhiteSpace(email))
            {
                var all = await _gateway.GetThongBaosAsync();
                notifications = all
                    .Where(tb => tb.NguoiDung != null && tb.NguoiDung.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
                ViewBag.Email = email;
            }
            else
            {
                notifications = (await _gateway.GetThongBaosAsync()).Take(20).ToList();
            }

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

        // GET: /ThongBao/ChiTiet/5
        public async Task<IActionResult> ChiTiet(int id)
        {
            var item = await _gateway.GetThongBaoByIdAsync(id);
            if (item == null)
            {
                TempData["Error"] = "Không tìm thấy thông báo.";
                return RedirectToAction(nameof(Index));
            }

            if (!item.DaDoc)
            {
                await _gateway.DanhDauDaDocAsync(id);
                item.DaDoc = true;
            }

            return View(item);
        }

        // POST: /ThongBao/DanhDauDaDoc/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DanhDauDaDoc(int id)
        {
            await _gateway.DanhDauDaDocAsync(id);
            return RedirectToAction(nameof(Index));
        }

        // POST: /ThongBao/DanhDauTatCaDaDoc
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DanhDauTatCaDaDoc()
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (maNguoiDung.HasValue)
            {
                await _gateway.DanhDauTatCaDaDocAsync(maNguoiDung.Value);
            }
            else
            {
                var unreadList = await _gateway.GetThongBaosAsync(daDoc: false);
                foreach (var item in unreadList)
                {
                    await _gateway.DanhDauDaDocAsync(item.MaThongBao);
                }
            }

            TempData["Success"] = "Đã đánh dấu tất cả thông báo là đã đọc!";
            return RedirectToAction(nameof(Index));
        }

        // GET: /ThongBao/LaySoLuongChuaDoc
        [HttpGet]
        public async Task<IActionResult> LaySoLuongChuaDoc()
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            int count;
            if (maNguoiDung.HasValue)
            {
                count = await _gateway.DemThongBaoChuaDocAsync(maNguoiDung.Value);
            }
            else
            {
                count = (await _gateway.GetThongBaosAsync(daDoc: false)).Count;
            }

            return Json(new { count });
        }
    }
}
