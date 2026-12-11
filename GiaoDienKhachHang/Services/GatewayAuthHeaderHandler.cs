using System.Net.Http.Headers;

namespace GiaoDienKhachHang.Services
{
    /// <summary>
    /// Tự động đính kèm JWT Bearer Token từ Session khách hàng và X-Correlation-Id vào mọi yêu cầu gửi tới CongKetNoiAPI.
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
                var token = ctx.Session.GetString("AccessToken");
                if (!string.IsNullOrWhiteSpace(token) && request.Headers.Authorization == null)
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                if (!request.Headers.Contains("X-Correlation-Id"))
                {
                    request.Headers.TryAddWithoutValidation("X-Correlation-Id",
                        $"CID-WEB-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..28]);
                }
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
