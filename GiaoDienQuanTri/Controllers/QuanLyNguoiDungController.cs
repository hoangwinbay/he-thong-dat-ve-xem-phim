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
            var emailError = ValidateEmailFormat(model.Email);
            if (emailError != null)
            {
                ModelState.AddModelError("Email", emailError);
            }

            var passwordError = ValidateStrongPassword(model.MatKhau);
            if (passwordError != null)
            {
                ModelState.AddModelError("MatKhau", passwordError);
            }

            var existingUsers = await _gateway.GetNguoiDungsAsync();
            if (!string.IsNullOrWhiteSpace(model.Email) &&
                existingUsers.Any(u => u.Email.Equals(model.Email.Trim(), StringComparison.OrdinalIgnoreCase)))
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

        private static string? ValidateEmailFormat(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "Email không được để trống.";

            var trimmed = email.Trim();
            if (trimmed.Length > 150)
                return "Email không được vượt quá 150 ký tự.";

            if (trimmed.Any(char.IsWhiteSpace) ||
                !System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
                return "Email không đúng định dạng hợp lệ (ví dụ: tennguoidung@domain.com).";

            var parts = trimmed.Split('@');
            if (parts.Length != 2 ||
                trimmed.Contains("..", StringComparison.Ordinal) ||
                parts[0].StartsWith('.') || parts[0].EndsWith('.') ||
                parts[1].StartsWith('.') || parts[1].EndsWith('.') ||
                parts[1].StartsWith('-') || parts[1].EndsWith('-'))
                return "Email không đúng định dạng hợp lệ (ví dụ: tennguoidung@domain.com).";

            return null;
        }

        private static string? ValidateStrongPassword(string? password)
        {
            if (string.IsNullOrEmpty(password))
                return "Mật khẩu không được để trống.";

            var missing = new List<string>();
            if (password.Length < 8 || password.Length > 100)
                missing.Add("từ 8 đến 100 ký tự");
            if (password.Any(char.IsWhiteSpace))
                missing.Add("không chứa khoảng trắng");
            if (!password.Any(c => c >= 'a' && c <= 'z'))
                missing.Add("ít nhất 1 chữ thường (a-z)");
            if (!password.Any(c => c >= 'A' && c <= 'Z'))
                missing.Add("ít nhất 1 chữ hoa (A-Z)");
            if (!password.Any(c => c >= '0' && c <= '9'))
                missing.Add("ít nhất 1 chữ số (0-9)");
            if (!password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)))
                missing.Add("ít nhất 1 ký tự đặc biệt (!@#$%^&*...)");

            return missing.Count > 0
                ? $"Mật khẩu chưa đạt yêu cầu: cần {string.Join(", ", missing)}."
                : null;
        }
    }
}
