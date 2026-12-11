using System.Text.RegularExpressions;

namespace DichVuQuanLyNguoiDung.Services
{
    public static class NguoiDungValidationHelper
    {
        private static readonly Regex StrictEmailRegex = new(
            @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$",
            RegexOptions.Compiled);

        private static readonly Regex PhoneRegex = new(
            @"^[0-9+\-\s]{9,15}$",
            RegexOptions.Compiled);

        public static List<string> ValidateEmail(string? email)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(email))
            {
                errors.Add("Email không được để trống.");
                return errors;
            }

            var trimmed = email.Trim();
            if (trimmed.Length > 150)
            {
                errors.Add("Email không được vượt quá 150 ký tự.");
            }

            if (trimmed.Any(char.IsWhiteSpace) || !StrictEmailRegex.IsMatch(trimmed))
            {
                errors.Add("Email không đúng định dạng hợp lệ (ví dụ: tennguoidung@domain.com).");
                return errors;
            }

            var parts = trimmed.Split('@');
            if (parts.Length != 2)
            {
                errors.Add("Email không đúng định dạng hợp lệ (ví dụ: tennguoidung@domain.com).");
                return errors;
            }

            var localPart = parts[0];
            var domainPart = parts[1];
            if (trimmed.Contains("..", StringComparison.Ordinal) ||
                localPart.StartsWith('.') || localPart.EndsWith('.') ||
                domainPart.StartsWith('.') || domainPart.EndsWith('.') ||
                domainPart.StartsWith('-') || domainPart.EndsWith('-'))
            {
                errors.Add("Email không đúng định dạng hợp lệ (ví dụ: tennguoidung@domain.com).");
            }

            return errors;
        }

        public static List<string> ValidatePassword(string? password)
        {
            var errors = new List<string>();
            if (string.IsNullOrEmpty(password))
            {
                errors.Add("Mật khẩu không được để trống.");
                return errors;
            }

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

            if (missing.Count > 0)
            {
                errors.Add($"Mật khẩu chưa đạt yêu cầu: cần {string.Join(", ", missing)}.");
            }

            return errors;
        }

        public static List<string> ValidateRegistration(string? hoTen, string? email, string? matKhau, string? soDienThoai)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(hoTen))
                errors.Add("Họ tên không được để trống.");
            else if (hoTen.Trim().Length > 100)
                errors.Add("Họ tên không được vượt quá 100 ký tự.");

            errors.AddRange(ValidateEmail(email));
            errors.AddRange(ValidatePassword(matKhau));

            if (!string.IsNullOrWhiteSpace(soDienThoai) && !PhoneRegex.IsMatch(soDienThoai.Trim()))
            {
                errors.Add("Số điện thoại không hợp lệ (cần từ 9 đến 15 chữ số).");
            }

            return errors;
        }
    }
}
