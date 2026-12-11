using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GiaoDienQuanTri.Filters
{
    /// <summary>
    /// Bộ lọc bảo mật toàn cục cho GiaoDienQuanTri:
    /// 1. Bắt buộc đăng nhập mới được truy cập mọi trang quản trị.
    /// 2. Kiểm tra đúng vai trò (chỉ cho phép QuanTri / QuanTriVien / NhanVien; chặn hoàn toàn KhachHang).
    /// 3. Phân hệ Quản lý Người dùng & Phân quyền chỉ dành riêng cho QuanTri.
    /// </summary>
    public class AdminRoleAuthFilter : IActionFilter
    {
        public static bool IsAllowedStaffRole(string? role) =>
            string.Equals(role, "QuanTri", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, "QuanTriVien", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, "NhanVien", StringComparison.OrdinalIgnoreCase);

        public static bool IsSuperAdminRole(string? role) =>
            string.Equals(role, "QuanTri", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, "QuanTriVien", StringComparison.OrdinalIgnoreCase);

        public void OnActionExecuting(ActionExecutingContext context)
        {
            var controller = context.RouteData.Values["controller"]?.ToString() ?? "";
            var action = context.RouteData.Values["action"]?.ToString() ?? "";

            // Cho phép truy cập trang Đăng nhập và Đăng xuất
            if (controller.Equals("TaiKhoan", StringComparison.OrdinalIgnoreCase) &&
                (action.Equals("DangNhap", StringComparison.OrdinalIgnoreCase) ||
                 action.Equals("DangXuat", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            var session = context.HttpContext.Session;
            var maNguoiDung = session.GetInt32("Admin_MaNguoiDung");
            var vaiTro = session.GetString("Admin_VaiTro");

            var req = context.HttpContext.Request;
            var returnUrl = req.Path + req.QueryString;

            if (!maNguoiDung.HasValue || !IsAllowedStaffRole(vaiTro))
            {
                session.Clear();
                if (context.Controller is Controller mvcCtrl)
                {
                    mvcCtrl.TempData["ErrorMessage"] = !maNguoiDung.HasValue
                        ? "Vui lòng đăng nhập bằng tài khoản Quản trị viên hoặc Nhân viên để truy cập hệ thống quản trị!"
                        : "Tài khoản của bạn không có vai trò truy cập vào trang Quản trị!";
                }

                context.Result = new RedirectToActionResult("DangNhap", "TaiKhoan", new { returnUrl });
                return;
            }

            // Chỉ Quản trị viên mới được vào Quản lý Người dùng & Phân quyền
            if (controller.Equals("QuanLyNguoiDung", StringComparison.OrdinalIgnoreCase) && !IsSuperAdminRole(vaiTro))
            {
                if (context.Controller is Controller mvcCtrl)
                {
                    mvcCtrl.TempData["ErrorMessage"] = "Chỉ tài khoản vai trò Quản trị viên (QuanTri) mới có quyền quản lý người dùng và phân quyền!";
                }
                context.Result = new RedirectToActionResult("Index", "TrangChu", null);
            }
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }
    }
}
