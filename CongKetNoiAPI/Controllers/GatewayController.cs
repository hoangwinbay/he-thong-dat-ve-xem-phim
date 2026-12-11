using Microsoft.AspNetCore.Mvc;
using CongKetNoiAPI.Services;

namespace CongKetNoiAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GatewayController : ControllerBase
    {
        private readonly IGatewayService _gatewayService;
        private readonly TraceLogStore _traceStore;
        private readonly IWebHostEnvironment _env;

        public GatewayController(
            IGatewayService gatewayService,
            TraceLogStore traceStore,
            IWebHostEnvironment env)
        {
            _gatewayService = gatewayService;
            _traceStore = traceStore;
            _env = env;
        }

        [HttpGet("health")]
        public async Task<IActionResult> GetHealth()
        {
            var health = await _gatewayService.CheckAllServicesHealthAsync();
            return Ok(health);
        }

        [HttpGet("services")]
        public IActionResult GetServices()
        {
            var services = _gatewayService.GetRegisteredServices();
            return Ok(services);
        }

        [HttpGet("routes")]
        public IActionResult GetRoutes()
        {
            var routes = _gatewayService.GetRouteInfoList();
            return Ok(routes);
        }

        [HttpGet("ping/{serviceId}")]
        public async Task<IActionResult> PingService(string serviceId)
        {
            var result = await _gatewayService.CheckServiceHealthAsync(serviceId);
            return Ok(result);
        }

        /// <summary>
        /// Tra cứu nhật ký phân tán gần nhất qua Gateway (kèm CorrelationId, thời gian, số lần retry, loại lỗi).
        /// </summary>
        [HttpGet("traces")]
        public IActionResult GetTraces([FromQuery] int limit = 100)
        {
            return Ok(new
            {
                count = _traceStore.GetRecent(limit).Count,
                traces = _traceStore.GetRecent(limit)
            });
        }

        /// <summary>
        /// Tra cứu toàn bộ dấu vết xử lý của một yêu cầu theo Correlation ID hoặc Business Key (ví dụ mã đơn đặt vé).
        /// </summary>
        [HttpGet("traces/{correlationId}")]
        public IActionResult GetTracesById(string correlationId)
        {
            var items = _traceStore.FindByCorrelationOrBusinessId(correlationId);
            return Ok(new
            {
                correlationId,
                count = items.Count,
                traces = items
            });
        }

        /// <summary>
        /// Cung cấp đặc tả OpenAPI 3.0.3 chuẩn YAML cho tài liệu API của hệ thống.
        /// </summary>
        [HttpGet("openapi.yaml")]
        public IActionResult GetOpenApiSpec()
        {
            var candidate1 = Path.Combine(_env.ContentRootPath, "..", "docs", "openapi_gateway.yaml");
            var candidate2 = Path.Combine(_env.ContentRootPath, "docs", "openapi_gateway.yaml");
            var path = System.IO.File.Exists(candidate1) ? candidate1 : candidate2;
            if (!System.IO.File.Exists(path))
            {
                return NotFound(new { message = "Chưa tìm thấy tệp docs/openapi_gateway.yaml" });
            }
            return PhysicalFile(Path.GetFullPath(path), "text/yaml; charset=utf-8");
        }
    }
}
