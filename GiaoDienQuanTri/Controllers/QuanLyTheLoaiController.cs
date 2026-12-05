using Microsoft.AspNetCore.Mvc;
using GiaoDienQuanTri.Models;
using GiaoDienQuanTri.Services;

namespace GiaoDienQuanTri.Controllers
{
    public class QuanLyTheLoaiController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public QuanLyTheLoaiController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> Index()
        {
            var list = await _gateway.GetTheLoaisAsync();
            return View(list.OrderBy(t => t.TenTheLoai).ToList());
        }

        public IActionResult Them()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Them(TheLoai model)
        {
            if (ModelState.IsValid)
            {
                var res = await _gateway.ThemTheLoaiAsync(model.TenTheLoai);
                if (res.Success)
                {
                    TempData["SuccessMessage"] = "Thêm thể loại mới thành công!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("TenTheLoai", res.ErrorMessage ?? "Tên thể loại đã tồn tại.");
            }
            return View(model);
        }

        public async Task<IActionResult> CapNhat(int id)
        {
            var tl = await _gateway.GetTheLoaiByIdAsync(id);
            if (tl == null) return NotFound();
            return View(tl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhat(int id, TheLoai model)
        {
            if (id != model.MaTheLoai) return NotFound();

            if (ModelState.IsValid)
            {
                var res = await _gateway.CapNhatTheLoaiAsync(id, model.TenTheLoai.Trim());
                if (res.Success)
                {
                    TempData["SuccessMessage"] = "Cập nhật thể loại thành công!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("TenTheLoai", res.ErrorMessage ?? "Không thể cập nhật thể loại.");
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Xoa(int id)
        {
            var tl = await _gateway.GetTheLoaiByIdAsync(id);
            if (tl != null)
            {
                if (tl.PhimTheLoais.Count > 0)
                {
                    TempData["ErrorMessage"] = $"Không thể xóa thể loại này vì đang có {tl.PhimTheLoais.Count} bộ phim liên kết.";
                    return RedirectToAction(nameof(Index));
                }

                await _gateway.XoaTheLoaiAsync(id);
                TempData["SuccessMessage"] = "Đã xóa thể loại thành công.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
