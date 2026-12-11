using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public TaiKhoanController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        [HttpGet]
        public IActionResult DangNhap(string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangNhap(string email, string matKhau, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Email và Mật khẩu.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            var res = await _gateway.DangNhapAsync(email.Trim(), matKhau);
            if (!res.Success || res.Data == null)
            {
                ViewBag.Error = res.ErrorMessage ?? "Email hoặc mật khẩu không chính xác, hoặc tài khoản đã bị khóa.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            var user = res.Data;
            HttpContext.Session.SetInt32("MaNguoiDung", user.MaNguoiDung);
            HttpContext.Session.SetString("HoTen", user.HoTen);
            HttpContext.Session.SetString("Email", user.Email);
            HttpContext.Session.SetString("VaiTro", user.VaiTro);
            if (!string.IsNullOrWhiteSpace(user.AccessToken))
            {
                HttpContext.Session.SetString("AccessToken", user.AccessToken);
            }

            TempData["Success"] = $"Chào mừng bạn trở lại, {user.HoTen}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "TrangChu");
        }

        [HttpGet]
        public IActionResult DangKy(string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangKy(string hoTen, string email, string matKhau, string? soDienThoai, string? returnUrl)
        {
            ViewBag.HoTen = hoTen;
            ViewBag.Email = email;
            ViewBag.SoDienThoai = soDienThoai;
            ViewBag.ReturnUrl = returnUrl;

            if (string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ họ tên, email và mật khẩu.";
                return View();
            }

            var emailError = ValidateEmailFormat(email);
            if (emailError != null)
            {
                ViewBag.Error = emailError;
                return View();
            }

            var passwordError = ValidateStrongPassword(matKhau);
            if (passwordError != null)
            {
                ViewBag.Error = passwordError;
                return View();
            }

            var res = await _gateway.DangKyAsync(hoTen.Trim(), email.Trim(), matKhau, soDienThoai?.Trim());
            if (!res.Success || res.Data == null)
            {
                ViewBag.Error = res.ErrorMessage ?? "Không thể đăng ký tài khoản.";
                return View();
            }

            var user = res.Data;
            HttpContext.Session.SetInt32("MaNguoiDung", user.MaNguoiDung);
            HttpContext.Session.SetString("HoTen", user.HoTen);
            HttpContext.Session.SetString("Email", user.Email);
            HttpContext.Session.SetString("VaiTro", user.VaiTro);
            if (!string.IsNullOrWhiteSpace(user.AccessToken))
            {
                HttpContext.Session.SetString("AccessToken", user.AccessToken);
            }

            TempData["Success"] = "Đăng ký tài khoản thành công!";
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "TrangChu");
        }

        public IActionResult DangXuat()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "Đã đăng xuất tài khoản.";
            return RedirectToAction("Index", "TrangChu");
        }

        [HttpGet]
        public async Task<IActionResult> ThongTinCaNhan()
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                return RedirectToAction("DangNhap", new { returnUrl = Url.Action("ThongTinCaNhan", "TaiKhoan") });
            }

            var user = await _gateway.GetNguoiDungByIdAsync(maNguoiDung.Value);
            if (user == null) return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatThongTin(string hoTen, string? soDienThoai)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue) return RedirectToAction("DangNhap");

            var res = await _gateway.CapNhatNguoiDungAsync(maNguoiDung.Value, hoTen.Trim(), soDienThoai?.Trim());
            if (!res.Success)
            {
                TempData["Error"] = res.ErrorMessage ?? "Không thể cập nhật thông tin.";
                return RedirectToAction("ThongTinCaNhan");
            }

            HttpContext.Session.SetString("HoTen", hoTen.Trim());
            TempData["Success"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("ThongTinCaNhan");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DoiMatKhau(string matKhauCu, string matKhauMoi, string xacNhanMatKhau)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue) return RedirectToAction("DangNhap");

            var pwError = ValidateStrongPassword(matKhauMoi);
            if (pwError != null)
            {
                TempData["Error"] = pwError;
                return RedirectToAction("ThongTinCaNhan");
            }

            if (matKhauMoi != xacNhanMatKhau)
            {
                TempData["Error"] = "Xác nhận mật khẩu mới không khớp.";
                return RedirectToAction("ThongTinCaNhan");
            }

            var res = await _gateway.DoiMatKhauAsync(maNguoiDung.Value, matKhauCu, matKhauMoi);
            if (!res.Success)
            {
                TempData["Error"] = res.ErrorMessage ?? "Mật khẩu hiện tại không đúng.";
                return RedirectToAction("ThongTinCaNhan");
            }

            TempData["Success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("ThongTinCaNhan");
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
