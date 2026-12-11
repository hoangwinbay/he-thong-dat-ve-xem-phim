using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using DichVuDatVe.DTOs;
using DichVuDatVe.Services;

namespace DichVuDatVe.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DatVeController : ControllerBase
    {
        private readonly IDatVeService _service;
        private readonly ILogger<DatVeController> _logger;

        public DatVeController(IDatVeService service, ILogger<DatVeController> logger)
        {
            _service = service;
            _logger = logger;
        }

        private string? GetCorrelationId() =>
            Request.Headers.TryGetValue("X-Correlation-Id", out var v) ? v.ToString() : null;

        [HttpPost]
        public async Task<IActionResult> TaoDonDatVe([FromBody] TaoDonDatVeDTO dto)
        {
            var cid = GetCorrelationId();
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "INVALID_BOOKING_MODEL",
                    retryable = false,
                    correlationId = cid,
                    message = "Dữ liệu tạo đơn đặt vé không hợp lệ."
                });
            }

            try
            {
                var donDatVe = await _service.TaoDonDatVeAsync(dto, cid);
                return CreatedAtAction(nameof(GetById), new { id = donDatVe.MaDatVe }, donDatVe);
            }
            catch (BusinessRuleException ex)
            {
                return StatusCode(ex.StatusCode, new
                {
                    errorType = "BusinessError",
                    errorCode = ex.ErrorCode,
                    retryable = false,
                    correlationId = cid,
                    message = ex.Message
                });
            }
            catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
            {
                return StatusCode(504, new
                {
                    errorType = "TimeoutError",
                    errorCode = "SUATCHIEU_GRPC_TIMEOUT",
                    retryable = true,
                    correlationId = cid,
                    message = "Hết thời gian chờ kết nối tới Dịch vụ Suất chiếu qua gRPC."
                });
            }
            catch (RpcException ex)
            {
                return StatusCode(503, new
                {
                    errorType = "ConnectionError",
                    errorCode = "SUATCHIEU_GRPC_UNAVAILABLE",
                    retryable = true,
                    correlationId = cid,
                    message = $"Lỗi kết nối gRPC tới Dịch vụ Suất chiếu: {ex.Status.Detail}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[CorrelationId={CorrelationId}] Lỗi khi tạo đơn đặt vé", cid);
                return StatusCode(500, new
                {
                    errorType = "SystemError",
                    retryable = false,
                    correlationId = cid,
                    message = "Lỗi hệ thống khi tạo đơn đặt vé."
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? trangThai = null, [FromQuery] int? maSuatChieu = null)
        {
            var list = await _service.GetAllAsync(trangThai, maSuatChieu);
            return Ok(list);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var donDatVe = await _service.GetByIdAsync(id);
            if (donDatVe == null)
            {
                return NotFound(new
                {
                    errorType = "BusinessError",
                    errorCode = "ORDER_NOT_FOUND",
                    retryable = false,
                    correlationId = GetCorrelationId(),
                    message = $"Không tìm thấy đơn đặt vé với mã {id}"
                });
            }
            return Ok(donDatVe);
        }

        [HttpGet("nguoidung/{maNguoiDung:int}")]
        public async Task<IActionResult> GetByNguoiDung(int maNguoiDung)
        {
            var list = await _service.GetByNguoiDungAsync(maNguoiDung);
            return Ok(list);
        }

        [HttpPut("{id:int}/trang-thai")]
        public async Task<IActionResult> CapNhatTrangThai(int id, [FromBody] CapNhatTrangThaiDatVeDTO dto)
        {
            var cid = GetCorrelationId();
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    retryable = false,
                    correlationId = cid,
                    message = "Trạng thái cập nhật không hợp lệ."
                });
            }

            try
            {
                var success = await _service.CapNhatTrangThaiAsync(id, dto.TrangThai, cid);
                if (!success)
                {
                    return NotFound(new
                    {
                        errorType = "BusinessError",
                        errorCode = "ORDER_NOT_FOUND",
                        retryable = false,
                        correlationId = cid,
                        message = $"Không tìm thấy đơn đặt vé với mã {id}"
                    });
                }
                return Ok(new { message = $"Đã cập nhật trạng thái đơn vé {id} thành '{dto.TrangThai}' thành công." });
            }
            catch (BusinessRuleException ex)
            {
                return StatusCode(ex.StatusCode, new
                {
                    errorType = "BusinessError",
                    errorCode = ex.ErrorCode,
                    retryable = false,
                    correlationId = cid,
                    message = ex.Message
                });
            }
        }

        [HttpPost("{id:int}/huy")]
        public async Task<IActionResult> HuyDonDatVe(int id)
        {
            var cid = GetCorrelationId();
            try
            {
                var success = await _service.HuyDonDatVeAsync(id, cid);
                if (!success)
                {
                    return NotFound(new
                    {
                        errorType = "BusinessError",
                        errorCode = "ORDER_NOT_FOUND",
                        retryable = false,
                        correlationId = cid,
                        message = $"Không tìm thấy đơn đặt vé với mã {id}"
                    });
                }
                return Ok(new { message = $"Đã hủy đơn đặt vé {id} thành công và giải phóng ghế." });
            }
            catch (BusinessRuleException ex)
            {
                return StatusCode(ex.StatusCode, new
                {
                    errorType = "BusinessError",
                    errorCode = ex.ErrorCode,
                    retryable = false,
                    correlationId = cid,
                    message = ex.Message
                });
            }
        }

        [HttpPost("{id:int}/gia-han")]
        public async Task<IActionResult> GiaHanGiuGhe(int id)
        {
            var cid = GetCorrelationId();
            try
            {
                var success = await _service.GiaHanGiuGheAsync(id, cid);
                if (!success)
                {
                    return NotFound(new
                    {
                        errorType = "BusinessError",
                        errorCode = "ORDER_NOT_FOUND",
                        retryable = false,
                        correlationId = cid,
                        message = $"Không tìm thấy đơn đặt vé với mã {id}"
                    });
                }
                return Ok(new
                {
                    thanhCong = true,
                    correlationId = cid,
                    message = $"Đã gia hạn thời gian giữ ghế cho đơn đặt vé #{id} thêm 5 phút (tổng 15 phút)."
                });
            }
            catch (BusinessRuleException ex)
            {
                return StatusCode(ex.StatusCode, new
                {
                    errorType = "BusinessError",
                    errorCode = ex.ErrorCode,
                    retryable = false,
                    correlationId = cid,
                    message = ex.Message
                });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var cid = GetCorrelationId();
            var success = await _service.DeleteAsync(id, cid);
            if (!success)
            {
                return NotFound(new
                {
                    errorType = "BusinessError",
                    errorCode = "ORDER_NOT_FOUND",
                    retryable = false,
                    correlationId = cid,
                    message = $"Không tìm thấy đơn đặt vé với mã {id}"
                });
            }
            return Ok(new { message = $"Đã xóa đơn đặt vé {id} thành công." });
        }
    }
}
