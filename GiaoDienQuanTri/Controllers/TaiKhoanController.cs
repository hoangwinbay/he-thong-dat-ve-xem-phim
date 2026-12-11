using Microsoft.AspNetCore.Mvc;
using GiaoDienQuanTri.Filters;
using GiaoDienQuanTri.Services;

namespace GiaoDienQuanTri.Controllers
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
            var currentId = HttpContext.Session.GetInt32("Admin_MaNguoiDung");
            var currentRole = HttpContext.Session.GetString("Admin_VaiTro");
            if (currentId.HasValue && AdminRoleAuthFilter.IsAllowedStaffRole(currentRole))
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);
                return RedirectToAction("Index", "TrangChu");
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangNhap(string email, string matKhau, string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Email và Mật khẩu quản trị.";
                return View();
            }

            var res = await _gateway.DangNhapQuanTriAsync(email, matKhau);
            if (!res.Success || res.Data == null)
            {
                ViewBag.Error = res.ErrorMessage ?? "Email hoặc mật khẩu không chính xác, hoặc tài khoản đã bị khóa.";
                return View();
            }

            var user = res.Data;
            // Kiểm tra chặt chẽ vai trò trước khi cấp phiên đăng nhập Quản trị
            if (!AdminRoleAuthFilter.IsAllowedStaffRole(user.VaiTro))
            {
                HttpContext.Session.Clear();
                ViewBag.Error = $"Từ chối truy cập: Tài khoản '{user.Email}' có vai trò '{user.VaiTro}', không được phép truy cập Hệ thống Quản trị CineGo! Chỉ Quản trị viên hoặc Nhân viên mới được vào.";
                return View();
            }

            HttpContext.Session.SetInt32("Admin_MaNguoiDung", user.MaNguoiDung);
            HttpContext.Session.SetString("Admin_HoTen", user.HoTen);
            HttpContext.Session.SetString("Admin_Email", user.Email);
            HttpContext.Session.SetString("Admin_VaiTro", user.VaiTro);
            if (!string.IsNullOrWhiteSpace(user.AccessToken))
            {
                HttpContext.Session.SetString("Admin_AccessToken", user.AccessToken);
            }

            TempData["SuccessMessage"] = $"Đăng nhập thành công! Xin chào {user.HoTen} (Vai trò: {user.VaiTro}).";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "TrangChu");
        }

        public IActionResult DangXuat()
        {
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "Đã đăng xuất khỏi hệ thống quản trị.";
            return RedirectToAction(nameof(DangNhap));
        }
    }
}
