using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DichVuQuanLyNguoiDung.Services
{
    /// <summary>
    /// Sinh JWT chuẩn RFC 7519 (HS256) không phụ thuộc gói ngoài, phục vụ xác thực và phân quyền tập trung tại API Gateway.
    /// </summary>
    public static class JwtTokenHelper
    {
        private const string DefaultSecret = "CineGo-Polyglot-SOA-gRPC-JWT-Secret-Key-2026-32Bytes!";

        public static string GetSecret(IConfiguration? config = null)
        {
            return config?["Jwt:Secret"]
                ?? Environment.GetEnvironmentVariable("JWT_SECRET")
                ?? DefaultSecret;
        }

        public static string GenerateToken(int maNguoiDung, string email, string hoTen, string vaiTro, IConfiguration? config = null, int expiresSeconds = 28800)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var exp = now + expiresSeconds;

            var headerJson = JsonSerializer.Serialize(new { alg = "HS256", typ = "JWT" });
            var payloadJson = JsonSerializer.Serialize(new
            {
                sub = maNguoiDung.ToString(),
                userId = maNguoiDung,
                email,
                name = hoTen,
                role = vaiTro,
                iss = "DichVuQuanLyNguoiDung",
                aud = "CongKetNoiAPI",
                iat = now,
                exp
            });

            var headerB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
            var payloadB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
            var unsignedToken = $"{headerB64}.{payloadB64}";

            var keyBytes = Encoding.UTF8.GetBytes(GetSecret(config));
            using var hmac = new HMACSHA256(keyBytes);
            var sigBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsignedToken));
            return $"{unsignedToken}.{Base64UrlEncode(sigBytes)}";
        }

        private static string Base64UrlEncode(byte[] input)
        {
            return Convert.ToBase64String(input)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
    }
}
