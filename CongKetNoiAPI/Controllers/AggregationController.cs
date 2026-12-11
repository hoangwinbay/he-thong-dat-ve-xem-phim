using Microsoft.AspNetCore.Mvc;
using CineGo.Grpc.DatVe;
using CongKetNoiAPI.Services;

namespace CongKetNoiAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AggregationController : ControllerBase
    {
        private readonly IGatewayAggregatorService _aggregatorService;
        private readonly JwtValidator _jwtValidator;
        private readonly IGatewayService _gatewayService;
        private readonly IGrpcChannelPool _grpcPool;

        public AggregationController(
            IGatewayAggregatorService aggregatorService,
            JwtValidator jwtValidator,
            IGatewayService gatewayService,
            IGrpcChannelPool grpcPool)
        {
            _aggregatorService = aggregatorService;
            _jwtValidator = jwtValidator;
            _gatewayService = gatewayService;
            _grpcPool = grpcPool;
        }

        [HttpGet("phim/{id:int}")]
        public async Task<IActionResult> GetPhimWithSuatChieu(int id)
        {
            var data = await _aggregatorService.GetPhimWithSuatChieuAsync(id);
            if (data.Phim == null)
            {
                return NotFound(new { errorType = "BusinessError", retryable = false, message = $"Không tìm thấy thông tin phim với mã {id}" });
            }
            return Ok(data);
        }

        [HttpGet("suatchieu/{id:int}/ghe")]
        public async Task<IActionResult> GetSuatChieuWithGhe(int id)
        {
            var data = await _aggregatorService.GetSuatChieuWithGheAsync(id);
            if (data.SuatChieu == null)
            {
                return NotFound(new { errorType = "BusinessError", retryable = false, message = $"Không tìm thấy thông tin suất chiếu với mã {id}" });
            }
            return Ok(data);
        }

        [HttpGet("datve/{id:int}")]
        public async Task<IActionResult> GetDonDatVeToanBo(int id)
        {
            var claims = _jwtValidator.ValidateAuthorizationHeader(Request.Headers.Authorization.ToString());
            if (!claims.IsValid)
            {
                return Unauthorized(new { errorType = "AuthenticationError", retryable = false, message = claims.ErrorMessage });
            }

            bool isStaff = string.Equals(claims.Role, "QuanTri", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(claims.Role, "NhanVien", StringComparison.OrdinalIgnoreCase);

            if (!isStaff)
            {
                var dvSvc = _gatewayService.GetRegisteredServices()
                    .FirstOrDefault(s => s.Id.Equals("DichVuDatVe", StringComparison.OrdinalIgnoreCase));
                if (dvSvc != null)
                {
                    var check = await _grpcPool.GetDatVeClient(dvSvc.GrpcUrl).LayDonChoThanhToanAsync(new DonDatVeIdRequest
                    {
                        MaDatVe = id,
                        CorrelationId = HttpContext.Items["CorrelationId"]?.ToString() ?? ""
                    });
                    if (check.TonTai && check.MaNguoiDung != claims.UserId)
                    {
                        return StatusCode(403, new
                        {
                            errorType = "AuthorizationError",
                            retryable = false,
                            message = $"Truy cập dữ liệu ngoài phạm vi được cấp: Đơn #{id} thuộc về khách hàng khác."
                        });
                    }
                }
            }

            var data = await _aggregatorService.GetDonDatVeToanBoAsync(id);
            if (data.DonDatVe == null)
            {
                return NotFound(new { errorType = "BusinessError", retryable = false, message = $"Không tìm thấy đơn đặt vé với mã {id}" });
            }
            return Ok(data);
        }
    }
}
