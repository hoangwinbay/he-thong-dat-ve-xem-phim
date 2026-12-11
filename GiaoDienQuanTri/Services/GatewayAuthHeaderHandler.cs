using System.Net.Http.Headers;

namespace GiaoDienQuanTri.Services
{
    /// <summary>
    /// Tự động đính kèm JWT Bearer Token từ Session Quản trị và X-Correlation-Id vào mọi yêu cầu gửi tới CongKetNoiAPI.
    /// </summary>
    public class GatewayAuthHeaderHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public GatewayAuthHeaderHandler(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var ctx = _httpContextAccessor.HttpContext;
            if (ctx != null)
            {
                var token = ctx.Session.GetString("Admin_AccessToken");
                if (!string.IsNullOrWhiteSpace(token) && request.Headers.Authorization == null)
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                if (!request.Headers.Contains("X-Correlation-Id"))
                {
                    request.Headers.TryAddWithoutValidation("X-Correlation-Id",
                        $"CID-ADM-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..28]);
                }
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
