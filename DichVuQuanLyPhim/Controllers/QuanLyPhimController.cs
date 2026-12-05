using Microsoft.AspNetCore.Mvc;
using DichVuQuanLyPhim.DTOs;
using DichVuQuanLyPhim.Services;

namespace DichVuQuanLyPhim.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class QuanLyPhimController : ControllerBase
    {
        private readonly IPhimService _service;

        public QuanLyPhimController(IPhimService service)
        {
            _service = service;
        }

        /// <summary>
        /// Lấy danh sách phim (có thể lọc theo trạng thái: DangChieu, SapChieu, NgungChieu)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? trangThai)
        {
            var phims = await _service.GetAllAsync(trangThai);
            return Ok(phims);
        }

        /// <summary>
        /// Xem thông tin chi tiết một bộ phim
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var phim = await _service.GetByIdAsync(id);
            if (phim == null)
            {
                return NotFound(new { message = $"Không tìm thấy phim có mã {id}." });
            }
            return Ok(phim);
        }

        /// <summary>
        /// Thêm phim mới
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ThemPhim([FromBody] ThemPhimDTO dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var created = await _service.ThemPhimAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.MaPhim }, created);
        }

        /// <summary>
        /// Cập nhật thông tin phim
        /// </summary>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> CapNhatPhim(int id, [FromBody] CapNhatPhimDTO dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var success = await _service.CapNhatPhimAsync(id, dto);
            if (!success)
            {
                return NotFound(new { message = $"Không tìm thấy phim có mã {id}." });
            }

            return Ok(new { message = "Cập nhật thông tin phim thành công!" });
        }

        /// <summary>
        /// Cập nhật trạng thái phim (DangChieu, SapChieu, NgungChieu)
        /// </summary>
        [HttpPatch("{id:int}/trang-thai")]
        public async Task<IActionResult> CapNhatTrangThai(int id, [FromBody] CapNhatTrangThaiDTO dto)
        {
            var success = await _service.CapNhatTrangThaiAsync(id, dto.TrangThai);
            if (!success)
            {
                return NotFound(new { message = $"Không tìm thấy phim có mã {id}." });
            }

            return Ok(new { message = $"Đã chuyển trạng thái phim thành '{dto.TrangThai}'." });
        }

        /// <summary>
        /// Xóa phim
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> XoaPhim(int id)
        {
            var success = await _service.XoaPhimAsync(id);
            if (!success)
            {
                return NotFound(new { message = $"Không tìm thấy phim có mã {id}." });
            }

            return Ok(new { message = "Đã xóa phim thành công." });
        }

        [HttpGet("the-loai")]
        public async Task<IActionResult> GetAllTheLoai()
        {
            var list = await _service.GetAllTheLoaiAsync();
            return Ok(list);
        }

        [HttpGet("the-loai/{id:int}")]
        public async Task<IActionResult> GetTheLoaiById(int id)
        {
            var item = await _service.GetTheLoaiByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { message = $"Không tìm thấy thể loại có mã {id}." });
            }
            return Ok(item);
        }

        [HttpPost("the-loai")]
        public async Task<IActionResult> ThemTheLoai([FromBody] ThemCapNhatTheLoaiDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var created = await _service.ThemTheLoaiAsync(dto);
                return CreatedAtAction(nameof(GetTheLoaiById), new { id = created.MaTheLoai }, created);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("the-loai/{id:int}")]
        public async Task<IActionResult> CapNhatTheLoai(int id, [FromBody] ThemCapNhatTheLoaiDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var success = await _service.CapNhatTheLoaiAsync(id, dto);
                if (!success) return NotFound(new { message = $"Không tìm thấy thể loại có mã {id}." });
                return Ok(new { message = "Cập nhật thể loại thành công!" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("the-loai/{id:int}")]
        public async Task<IActionResult> XoaTheLoai(int id)
        {
            var success = await _service.XoaTheLoaiAsync(id);
            if (!success) return NotFound(new { message = $"Không tìm thấy thể loại có mã {id}." });
            return Ok(new { message = "Đã xóa thể loại thành công." });
        }
    }
}

