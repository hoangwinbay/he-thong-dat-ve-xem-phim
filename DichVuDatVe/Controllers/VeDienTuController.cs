using Microsoft.AspNetCore.Mvc;
using DichVuDatVe.DTOs;
using DichVuDatVe.Services;

namespace DichVuDatVe.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VeDienTuController : ControllerBase
    {
        private readonly IDatVeService _service;

        public VeDienTuController(IDatVeService service)
        {
            _service = service;
        }

        private string? GetCorrelationId() =>
            Request.Headers.TryGetValue("X-Correlation-Id", out var v) ? v.ToString() : null;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? trangThai = null)
        {
            var list = await _service.GetAllVeAsync(trangThai);
            return Ok(list);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var ticket = await _service.GetVeByIdAsync(id);
            if (ticket == null)
                return NotFound(new { errorType = "BusinessError", retryable = false, message = $"Không tìm thấy vé #{id}" });
            return Ok(ticket);
        }

        [HttpGet("datve/{maDatVe:int}")]
        public async Task<IActionResult> GetByDatVeId(int maDatVe)
        {
            var tickets = await _service.GetVeByDatVeIdAsync(maDatVe);
            return Ok(tickets);
        }

        [HttpGet("qr/{maQR}")]
        public async Task<IActionResult> GetByMaQR(string maQR)
        {
            var ticket = await _service.GetVeByMaQRAsync(maQR);
            if (ticket == null)
                return NotFound(new { errorType = "BusinessError", retryable = false, message = "Không tìm thấy vé với mã QR được cung cấp" });
            return Ok(ticket);
        }

        [HttpPost("phat-hanh/{maDatVe:int}")]
        public async Task<IActionResult> PhatHanhVe(int maDatVe)
        {
            var cid = GetCorrelationId();
            try
            {
                var tickets = await _service.PhatHanhVeChoDonDatVeAsync(maDatVe, cid);
                return Ok(new
                {
                    success = true,
                    message = $"Phát hành {tickets.Count} vé điện tử thành công!",
                    data = tickets
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { success = false, errorType = "BusinessError", retryable = false, correlationId = cid, message = ex.Message });
            }
            catch (BusinessRuleException ex)
            {
                return StatusCode(ex.StatusCode, new
                {
                    success = false,
                    errorType = "BusinessError",
                    errorCode = ex.ErrorCode,
                    retryable = false,
                    correlationId = cid,
                    message = ex.Message
                });
            }
        }

        [HttpPost("soat-ve")]
        public async Task<IActionResult> SoatVe([FromBody] KiemTraVeRequestDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { errorType = "ValidationError", retryable = false, message = "Vui lòng nhập mã QR cần soát." });
            var result = await _service.KiemTraVaSoatVeAsync(request.MaQR);
            return Ok(result);
        }

        [HttpPost("{id:int}/huy")]
        public async Task<IActionResult> HuyVe(int id)
        {
            try
            {
                var success = await _service.HuyVeAsync(id);
                if (!success)
                    return NotFound(new { success = false, errorType = "BusinessError", retryable = false, message = "Không tìm thấy vé cần hủy" });
                return Ok(new { success = true, message = "Đã hủy vé thành công" });
            }
            catch (BusinessRuleException ex)
            {
                return StatusCode(ex.StatusCode, new { success = false, errorType = "BusinessError", errorCode = ex.ErrorCode, retryable = false, message = ex.Message });
            }
        }
    }
}
