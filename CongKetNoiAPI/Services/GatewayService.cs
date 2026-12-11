using System.Diagnostics;
using CineGo.Grpc.Gateway;
using CongKetNoiAPI.Models;

namespace CongKetNoiAPI.Services
{
    public class GatewayService : IGatewayService
    {
        private readonly List<ServiceRouteConfig> _routes = new();
        private readonly IGrpcChannelPool _grpcPool;
        private readonly ILogger<GatewayService> _logger;

        public GatewayService(IConfiguration configuration, IGrpcChannelPool grpcPool, ILogger<GatewayService> logger)
        {
            _grpcPool = grpcPool;
            _logger = logger;

            var section = configuration.GetSection("Microservices");
            foreach (var child in section.GetChildren())
            {
                var route = child.Get<ServiceRouteConfig>();
                if (route != null && !string.IsNullOrWhiteSpace(route.Prefix))
                {
                    _routes.Add(route);
                }
            }
        }

        public List<ServiceRouteConfig> GetRegisteredServices()
        {
            return _routes
                .GroupBy(s => s.Id, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
        }

        public ServiceRouteConfig? MatchRoute(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;

            var normalizedPath = path.ToLowerInvariant();
            return _routes.FirstOrDefault(s =>
                normalizedPath.Equals(s.Prefix.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase) ||
                normalizedPath.StartsWith(s.Prefix.ToLowerInvariant() + "/", StringComparison.OrdinalIgnoreCase));
        }

        public async Task<GatewayHealthResponse> CheckAllServicesHealthAsync()
        {
            var distinctServices = GetRegisteredServices();
            var tasks = distinctServices.Select(s => CheckServiceHealthAsync(s.Id));
            var list = (await Task.WhenAll(tasks)).ToList();
            var healthyCount = list.Count(r => r.IsHealthy);

            return new GatewayHealthResponse
            {
                GatewayName = "CINEGO Polyglot SOA gRPC API Gateway",
                Version = "3.0.0",
                TransportProtocol = "gRPC (HTTP/2 + Protocol Buffers)",
                Status = healthyCount == list.Count
                    ? "Tất cả 6 dịch vụ SOA đa ngôn ngữ kết nối gRPC (HTTP/2) hoạt động tốt"
                    : $"{healthyCount}/{list.Count} dịch vụ gRPC sẵn sàng",
                Timestamp = DateTime.Now,
                TotalServices = list.Count,
                HealthyServices = healthyCount,
                Services = list
            };
        }

        public async Task<ServiceHealthStatus> CheckServiceHealthAsync(string serviceId)
        {
            var service = GetRegisteredServices()
                .FirstOrDefault(s => s.Id.Equals(serviceId, StringComparison.OrdinalIgnoreCase));

            if (service == null)
            {
                return new ServiceHealthStatus
                {
                    Id = serviceId,
                    Name = "Không xác định",
                    IsHealthy = false,
                    ErrorMessage = "Không tìm thấy cấu hình dịch vụ trong Gateway."
                };
            }

            var status = new ServiceHealthStatus
            {
                Id = service.Id,
                Name = service.Name,
                Language = service.Language,
                BaseUrl = service.BaseUrl,
                GrpcUrl = service.GrpcUrl,
                Protocol = "gRPC (HTTP/2 + Protobuf)",
                Prefix = service.Prefix,
                LastChecked = DateTime.Now
            };

            var sw = Stopwatch.StartNew();
            try
            {
                var client = _grpcPool.GetClient(service.GrpcUrl);
                var reply = await client.CheckHealthAsync(
                    new HealthCheckRequest { Caller = "CongKetNoiAPI" },
                    deadline: DateTime.UtcNow.AddSeconds(4));
                sw.Stop();

                status.ResponseTimeMs = sw.ElapsedMilliseconds;
                status.StatusCode = 200;
                status.IsHealthy = string.Equals(reply.Status, "Running", StringComparison.OrdinalIgnoreCase);
                status.Protocol = reply.Protocol;
            }
            catch (Exception ex)
            {
                sw.Stop();
                status.ResponseTimeMs = sw.ElapsedMilliseconds;
                status.IsHealthy = false;
                status.ErrorMessage = ex.Message;
                _logger.LogWarning("gRPC HealthCheck dịch vụ {ServiceName} ({GrpcUrl}) thất bại: {Message}",
                    service.Name, service.GrpcUrl, ex.Message);
            }

            return status;
        }

        public List<RouteInfoDto> GetRouteInfoList()
        {
            return _routes.Select(s => new RouteInfoDto
            {
                ServiceId = s.Id,
                ServiceName = s.Name,
                Language = s.Language,
                Protocol = "gRPC (HTTP/2 + Protobuf)",
                RoutePrefix = s.Prefix,
                TargetGrpcUrl = s.GrpcUrl,
                TargetBaseUrl = s.BaseUrl,
                TargetPrefix = s.TargetPrefix,
                Description = s.Description,
                SampleClientUrl = $"http://localhost:5005{s.Prefix}",
                SampleForwardedUrl = $"grpc://{s.GrpcUrl.Replace("http://", "")} -> {s.TargetPrefix}"
            }).ToList();
        }
    }
}
