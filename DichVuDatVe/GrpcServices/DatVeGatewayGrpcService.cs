using System.Text;
using CineGo.Grpc.Gateway;
using Grpc.Core;

namespace DichVuDatVe.GrpcServices
{
    public class DatVeGatewayGrpcService : CineGoServiceNode.CineGoServiceNodeBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<DatVeGatewayGrpcService> _logger;

        public DatVeGatewayGrpcService(
            IHttpClientFactory httpClientFactory,
            IConfiguration config,
            ILogger<DatVeGatewayGrpcService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
            _logger = logger;
        }

        public override Task<HealthCheckReply> CheckHealth(HealthCheckRequest request, ServerCallContext context)
        {
            int grpcPort = int.Parse(_config["GRPC_PORT"] ?? "6086");
            return Task.FromResult(new HealthCheckReply
            {
                ServiceName = "DichVuDatVe",
                Language = "C# (.NET 8 ASP.NET Core + Grpc.AspNetCore)",
                Protocol = "gRPC (HTTP/2 + Protobuf)",
                GrpcPort = grpcPort,
                Status = "Running",
                Timestamp = DateTime.Now.ToString("O")
            });
        }

        public override async Task<GrpcOperationReply> InvokeOperation(GrpcOperationRequest request, ServerCallContext context)
        {
            var correlationId = string.IsNullOrWhiteSpace(request.CorrelationId)
                ? $"CID-{Guid.NewGuid():N}"[..16]
                : request.CorrelationId;

            _logger.LogInformation("[CorrelationId={CorrelationId}] [DichVuDatVe] gRPC {Method} {Path}",
                correlationId, request.Method, request.Path);

            var client = _httpClientFactory.CreateClient("LocalLoopback");
            var path = request.Path.StartsWith("/") ? request.Path : "/" + request.Path;
            if (!string.IsNullOrWhiteSpace(request.QueryString))
            {
                var qs = request.QueryString.StartsWith("?") ? request.QueryString : "?" + request.QueryString;
                path += qs;
            }

            using var httpReq = new HttpRequestMessage(new HttpMethod(request.Method), path);
            httpReq.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
            if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                httpReq.Headers.TryAddWithoutValidation("X-Idempotency-Key", request.IdempotencyKey);
            }

            if (!string.IsNullOrEmpty(request.JsonBody) &&
                !HttpMethods.IsGet(request.Method) &&
                !HttpMethods.IsHead(request.Method))
            {
                httpReq.Content = new StringContent(request.JsonBody, Encoding.UTF8, "application/json");
            }

            using var resp = await client.SendAsync(httpReq, context.CancellationToken);
            var body = await resp.Content.ReadAsStringAsync(context.CancellationToken);

            return new GrpcOperationReply
            {
                StatusCode = (int)resp.StatusCode,
                JsonBody = body,
                ContentType = resp.Content.Headers.ContentType?.ToString() ?? "application/json",
                ErrorMessage = resp.IsSuccessStatusCode ? "" : body,
                ErrorType = resp.IsSuccessStatusCode ? "" : ((int)resp.StatusCode >= 500 ? "ServiceError" : "BusinessError"),
                CorrelationId = correlationId
            };
        }
    }
}
