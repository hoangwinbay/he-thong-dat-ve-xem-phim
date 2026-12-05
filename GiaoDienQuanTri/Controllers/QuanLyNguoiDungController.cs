using Microsoft.AspNetCore.Mvc;
using GiaoDienQuanTri.Models;
using GiaoDienQuanTri.Services;

namespace GiaoDienQuanTri.Controllers
{
    public class QuanLyNguoiDungController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public QuanLyNguoiDungController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> Index(string? search, string? vaiTro)
        {
            IEnumerable<NguoiDung> query = await _gateway.GetNguoiDungsAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u =>
                    u.HoTen.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    u.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (u.SoDienThoai != null && u.SoDienThoai.Contains(search, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(vaiTro))
            {
                query = query.Where(u => u.VaiTro == vaiTro);
            }

            ViewBag.Search = search;
            ViewBag.VaiTro = vaiTro;
            return View(query.OrderByDescending(u => u.MaNguoiDung).ToList());
        }

        public IActionResult Them()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Them(NguoiDung model)
        {
            var existingUsers = await _gateway.GetNguoiDungsAsync();
            if (existingUsers.Any(u => u.Email.Equals(model.Email, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng.");
            }

            if (ModelState.IsValid)
            {
                var res = await _gateway.ThemNguoiDungAsync(model);
                if (res.Success)
                {
                    TempData["SuccessMessage"] = "Thêm người dùng mới thành công!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Không thể thêm người dùng.");
            }
            return View(model);
        }

        public async Task<IActionResult> CapNhat(int id)
        {
            var user = await _gateway.GetNguoiDungByIdAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhat(int id, NguoiDung model)
        {
            if (id != model.MaNguoiDung) return NotFound();

            if (ModelState.IsValid)
            {
                var res = await _gateway.CapNhatNguoiDungAsync(id, model);
                if (res.Success)
                {
                    TempData["SuccessMessage"] = "Cập nhật người dùng thành công!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Không thể cập nhật người dùng.");
            }
            return View(model);
        }

        public async Task<IActionResult> ChiTiet(int id)
        {
            var user = await _gateway.GetNguoiDungByIdAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> Xoa(int id)
        {
            var res = await _gateway.XoaNguoiDungAsync(id);
            if (res.Success)
            {
                TempData["SuccessMessage"] = "Đã xóa người dùng thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = res.ErrorMessage ?? "Không thể xóa người dùng.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
