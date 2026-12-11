using System.Diagnostics;

namespace CongKetNoiAPI.Middlewares
{
    /// <summary>
    /// Khởi tạo hoặc kế thừa X-Correlation-Id cho mọi yêu cầu đi qua API Gateway để truy vết xuyên dịch vụ.
    /// </summary>
    public class GatewayLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GatewayLoggingMiddleware> _logger;

        public GatewayLoggingMiddleware(RequestDelegate next, ILogger<GatewayLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var correlationId = context.Request.Headers.TryGetValue("X-Correlation-Id", out var cidHeader) &&
                                !string.IsNullOrWhiteSpace(cidHeader.ToString())
                ? cidHeader.ToString().Trim()
                : $"CID-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..27];

            context.Items["CorrelationId"] = correlationId;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers["X-Correlation-Id"] = correlationId;
                return Task.CompletedTask;
            });

            var sw = Stopwatch.StartNew();
            var path = context.Request.Path;
            var method = context.Request.Method;

            try
            {
                await _next(context);
                sw.Stop();

                if (path.StartsWithSegments("/api"))
                {
                    _logger.LogInformation(
                        "[CorrelationId={CorrelationId}] [Gateway] {Method} {Path} -> HTTP {StatusCode} ({Duration}ms)",
                        correlationId, method, path, context.Response.StatusCode, sw.ElapsedMilliseconds);
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex,
                    "[CorrelationId={CorrelationId}] [Gateway Error] {Method} {Path} thất bại sau {Duration}ms: {Message}",
                    correlationId, method, path, sw.ElapsedMilliseconds, ex.Message);
                throw;
            }
        }
    }
}
