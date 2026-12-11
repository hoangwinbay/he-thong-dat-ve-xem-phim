using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CongKetNoiAPI.Services
{
    public record JwtClaimsResult(bool IsValid, int UserId, string Email, string Role, string? ErrorMessage);

    /// <summary>
    /// Xác thực chữ ký HMAC-SHA256 và thời hạn của JWT Bearer Token phát hành bởi DichVuQuanLyNguoiDung.
    /// </summary>
    public class JwtValidator
    {
        private const string DefaultSecret = "CineGo-Polyglot-SOA-gRPC-JWT-Secret-Key-2026-32Bytes!";
        private readonly string _secret;

        public JwtValidator(IConfiguration config)
        {
            _secret = config["Jwt:Secret"]
                ?? Environment.GetEnvironmentVariable("JWT_SECRET")
                ?? DefaultSecret;
        }

        public JwtClaimsResult ValidateAuthorizationHeader(string? authHeader)
        {
            if (string.IsNullOrWhiteSpace(authHeader) ||
                !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return new JwtClaimsResult(false, 0, "", "", "Thiếu Bearer Token xác thực trong header Authorization.");
            }

            var token = authHeader["Bearer ".Length..].Trim();
            return ValidateToken(token);
        }

        public JwtClaimsResult ValidateToken(string token)
        {
            try
            {
                var parts = token.Split('.');
                if (parts.Length != 3)
                {
                    return new JwtClaimsResult(false, 0, "", "", "Định dạng JWT không hợp lệ.");
                }

                var unsigned = $"{parts[0]}.{parts[1]}";
                using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_secret));
                var expectedSig = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsigned));
                var actualSig = Base64UrlDecode(parts[2]);

                if (!CryptographicOperations.FixedTimeEquals(expectedSig, actualSig))
                {
                    return new JwtClaimsResult(false, 0, "", "", "Chữ ký JWT không hợp lệ.");
                }

                var payloadBytes = Base64UrlDecode(parts[1]);
                using var doc = JsonDocument.Parse(payloadBytes);
                var root = doc.RootElement;

                if (root.TryGetProperty("exp", out var expEl) && expEl.TryGetInt64(out var expUnix))
                {
                    if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expUnix)
                    {
                        return new JwtClaimsResult(false, 0, "", "", "Phiên đăng nhập JWT đã hết hạn.");
                    }
                }

                int userId = 0;
                if (root.TryGetProperty("userId", out var uidEl))
                {
                    uidEl.TryGetInt32(out userId);
                }
                else if (root.TryGetProperty("sub", out var subEl))
                {
                    int.TryParse(subEl.GetString(), out userId);
                }

                var email = root.TryGetProperty("email", out var emEl) ? emEl.GetString() ?? "" : "";
                var role = root.TryGetProperty("role", out var rlEl) ? rlEl.GetString() ?? "" : "";

                if (userId <= 0 || string.IsNullOrWhiteSpace(role))
                {
                    return new JwtClaimsResult(false, 0, "", "", "JWT thiếu thông tin định danh hoặc vai trò.");
                }

                return new JwtClaimsResult(true, userId, email, role, null);
            }
            catch (Exception ex)
            {
                return new JwtClaimsResult(false, 0, "", "", $"Không thể giải mã JWT: {ex.Message}");
            }
        }

        private static byte[] Base64UrlDecode(string input)
        {
            var s = input.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
            }
            return Convert.FromBase64String(s);
        }
    }
}
