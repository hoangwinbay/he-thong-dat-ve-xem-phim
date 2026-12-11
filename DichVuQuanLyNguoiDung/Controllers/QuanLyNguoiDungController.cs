using Microsoft.AspNetCore.Mvc;
using DichVuQuanLyNguoiDung.DTOs;
using DichVuQuanLyNguoiDung.Services;

namespace DichVuQuanLyNguoiDung.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class QuanLyNguoiDungController : ControllerBase
    {
        private readonly INguoiDungService _service;
        private readonly IConfiguration _config;

        public QuanLyNguoiDungController(INguoiDungService service, IConfiguration config)
        {
            _service = service;
            _config = config;
        }

        /// <summary>
        /// Đăng ký tài khoản mới và cấp JWT Bearer Token (vai trò mặc định KhachHang)
        /// </summary>
        [HttpPost("dang-ky")]
        public async Task<IActionResult> DangKy([FromBody] DangKyDTO dto)
        {
            if (dto == null)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "INVALID_REGISTER_DATA",
                    retryable = false,
                    message = "Dữ liệu đăng ký không hợp lệ."
                });
            }

            var validationErrors = NguoiDungValidationHelper.ValidateRegistration(
                dto.HoTen, dto.Email, dto.MatKhau, dto.SoDienThoai);
            if (validationErrors.Count > 0)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "INVALID_REGISTER_DATA",
                    retryable = false,
                    message = string.Join(" ", validationErrors),
                    errors = validationErrors
                });
            }

            try
            {
                var result = await _service.DangKyAsync(dto);
                var token = JwtTokenHelper.GenerateToken(
                    result.MaNguoiDung, result.Email, result.HoTen, result.VaiTro, _config);

                return CreatedAtAction(nameof(GetById), new { id = result.MaNguoiDung }, new
                {
                    maNguoiDung = result.MaNguoiDung,
                    hoTen = result.HoTen,
                    email = result.Email,
                    soDienThoai = result.SoDienThoai,
                    vaiTro = result.VaiTro,
                    ngayTao = result.NgayTao,
                    trangThai = result.TrangThai,
                    token,
                    tokenType = "Bearer",
                    expiresIn = 28800
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "INVALID_REGISTER_DATA",
                    retryable = false,
                    message = ex.Message
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    errorType = "BusinessError",
                    errorCode = "EMAIL_ALREADY_EXISTS",
                    retryable = false,
                    message = ex.Message
                });
            }
        }

        /// <summary>
        /// Đăng nhập hệ thống, xác thực PBKDF2-HMAC-SHA256 và cấp JWT Bearer Token
        /// </summary>
        [HttpPost("dang-nhap")]
        public async Task<IActionResult> DangNhap([FromBody] DangNhapDTO dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "INVALID_LOGIN_DATA",
                    retryable = false,
                    message = "Vui lòng nhập đầy đủ Email và Mật khẩu."
                });
            }

            var result = await _service.DangNhapAsync(dto);
            if (result == null)
            {
                return Unauthorized(new
                {
                    errorType = "AuthenticationError",
                    errorCode = "INVALID_CREDENTIALS",
                    retryable = false,
                    message = "Email hoặc mật khẩu không chính xác, hoặc tài khoản đã bị khóa."
                });
            }

            var token = JwtTokenHelper.GenerateToken(
                result.MaNguoiDung, result.Email, result.HoTen, result.VaiTro, _config);

            return Ok(new
            {
                message = "Đăng nhập thành công!",
                token,
                tokenType = "Bearer",
                expiresIn = 28800,
                data = result
            });
        }

        [HttpPost("dang-xuat")]
        public IActionResult DangXuat()
        {
            return Ok(new { message = "Đăng xuất thành công!" });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _service.GetAllAsync();
            return Ok(list);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var user = await _service.GetByIdAsync(id);
            if (user == null)
            {
                return NotFound(new
                {
                    errorType = "BusinessError",
                    errorCode = "USER_NOT_FOUND",
                    retryable = false,
                    message = $"Không tìm thấy người dùng có mã {id}."
                });
            }
            return Ok(user);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> CapNhat(int id, [FromBody] CapNhatNguoiDungDTO dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "INVALID_USER_UPDATE",
                    retryable = false,
                    message = "Dữ liệu cập nhật người dùng không hợp lệ."
                });
            }

            var success = await _service.CapNhatAsync(id, dto);
            if (!success)
            {
                return NotFound(new
                {
                    errorType = "BusinessError",
                    errorCode = "USER_NOT_FOUND",
                    retryable = false,
                    message = $"Không tìm thấy người dùng có mã {id}."
                });
            }

            return Ok(new { message = "Cập nhật thông tin thành công!" });
        }

        [HttpPut("{id:int}/phan-quyen")]
        public async Task<IActionResult> PhanQuyen(int id, [FromBody] PhanQuyenDTO dto)
        {
            var allowedRoles = new[] { "KhachHang", "NhanVien", "QuanTri" };
            if (!allowedRoles.Contains(dto.VaiTro))
            {
                return BadRequest(new
                {
                    errorType = "BusinessError",
                    errorCode = "INVALID_ROLE",
                    retryable = false,
                    message = $"Vai trò '{dto.VaiTro}' không hợp lệ. Chỉ chấp nhận: KhachHang, NhanVien, QuanTri."
                });
            }

            var success = await _service.PhanQuyenAsync(id, dto);
            if (!success)
            {
                return NotFound(new
                {
                    errorType = "BusinessError",
                    errorCode = "USER_NOT_FOUND",
                    retryable = false,
                    message = $"Không tìm thấy người dùng có mã {id}."
                });
            }

            return Ok(new { message = $"Đã cập nhật vai trò thành '{dto.VaiTro}'." });
        }

        [HttpPut("{id:int}/doi-mat-khau")]
        public async Task<IActionResult> DoiMatKhau(int id, [FromBody] DoiMatKhauDTO dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.MatKhauCu))
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "INVALID_PASSWORD_INPUT",
                    retryable = false,
                    message = "Vui lòng nhập mật khẩu hiện tại."
                });
            }

            var pwErrors = NguoiDungValidationHelper.ValidatePassword(dto.MatKhauMoi);
            if (pwErrors.Count > 0)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "WEAK_PASSWORD",
                    retryable = false,
                    message = string.Join(" ", pwErrors),
                    errors = pwErrors
                });
            }

            try
            {
                var success = await _service.DoiMatKhauAsync(id, dto);
                if (!success)
                {
                    return BadRequest(new
                    {
                        errorType = "BusinessError",
                        errorCode = "WRONG_OLD_PASSWORD",
                        retryable = false,
                        message = "Mật khẩu cũ không chính xác hoặc người dùng không tồn tại."
                    });
                }

                return Ok(new { message = "Đổi mật khẩu thành công!" });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    errorType = "ValidationError",
                    errorCode = "WEAK_PASSWORD",
                    retryable = false,
                    message = ex.Message
                });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Xoa(int id)
        {
            var success = await _service.XoaAsync(id);
            if (!success)
            {
                return NotFound(new
                {
                    errorType = "BusinessError",
                    errorCode = "USER_NOT_FOUND",
                    retryable = false,
                    message = $"Không tìm thấy người dùng có mã {id}."
                });
            }

            return Ok(new { message = "Đã xóa người dùng thành công." });
        }
    }
}
