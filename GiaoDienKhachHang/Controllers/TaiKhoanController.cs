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

            TempData["Success"] = $"Chào mừng bạn trở lại, {user.HoTen}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "TrangChu");
        }

        [HttpGet]
        public IActionResult DangKy()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangKy(string hoTen, string email, string matKhau, string? soDienThoai)
        {
            if (string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Error = "Vui lòng nhập họ tên, email và mật khẩu.";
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

            TempData["Success"] = "Đăng ký tài khoản thành công!";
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

            if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 6)
            {
                TempData["Error"] = "Mật khẩu mới phải từ 6 ký tự trở lên.";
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
    }
}
