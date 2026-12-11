using System.Net.Http.Json;
using System.Text.Json;
using GiaoDienQuanTri.Models;

namespace GiaoDienQuanTri.Services
{
    public record GatewayResult<T>(bool Success, T? Data, string? ErrorMessage);

    public class SoaGatewayClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        public SoaGatewayClient(HttpClient http)
        {
            _http = http;
        }

        // ======================== NGUOI DUNG ========================
        public async Task<List<NguoiDung>> GetNguoiDungsAsync()
        {
            var list = await GetListAsync<NguoiDungGatewayDto>("api/nguoidung");
            return list.Select(MapNguoiDung).ToList();
        }

        public async Task<NguoiDung?> GetNguoiDungByIdAsync(int id)
        {
            var dto = await GetOrNullAsync<NguoiDungGatewayDto>($"api/nguoidung/{id}");
            return dto == null ? null : MapNguoiDung(dto);
        }

        public async Task<GatewayResult<NguoiDung>> DangNhapQuanTriAsync(string email, string matKhau)
        {
            var resp = await _http.PostAsJsonAsync("api/nguoidung/dang-nhap", new
            {
                Email = email.Trim(),
                MatKhau = matKhau
            });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, null, await ExtractErrorAsync(resp, "Email hoặc mật khẩu không chính xác."));
            }

            var wrapper = await resp.Content.ReadFromJsonAsync<DangNhapAdminResponseDto>(JsonOpts);
            if (wrapper?.Data == null)
            {
                return new(false, null, "Không thể đọc thông tin tài khoản từ dịch vụ xác thực.");
            }

            var user = MapNguoiDung(wrapper.Data);
            user.AccessToken = wrapper.Token;
            return new(true, user, null);
        }

        public async Task<GatewayResult<NguoiDung>> ThemNguoiDungAsync(NguoiDung model)
        {
            var resp = await _http.PostAsJsonAsync("api/nguoidung/dang-ky", new
            {
                model.HoTen,
                model.Email,
                model.MatKhau,
                model.SoDienThoai
            });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, null, await ExtractErrorAsync(resp, "Không thể thêm người dùng."));
            }

            var created = await resp.Content.ReadFromJsonAsync<NguoiDungGatewayDto>(JsonOpts);
            if (created != null)
            {
                if (!string.Equals(model.VaiTro, created.VaiTro, StringComparison.OrdinalIgnoreCase))
                {
                    await _http.PutAsJsonAsync($"api/nguoidung/{created.MaNguoiDung}/phan-quyen", new { model.VaiTro });
                }
                if (!model.TrangThai)
                {
                    await _http.PutAsJsonAsync($"api/nguoidung/{created.MaNguoiDung}", new
                    {
                        model.HoTen,
                        model.SoDienThoai,
                        TrangThai = (bool?)model.TrangThai
                    });
                }
            }

            return new(true, created == null ? null : MapNguoiDung(created), null);
        }

        public async Task<GatewayResult<bool>> CapNhatNguoiDungAsync(int id, NguoiDung model)
        {
            var resp = await _http.PutAsJsonAsync($"api/nguoidung/{id}", new
            {
                model.HoTen,
                model.SoDienThoai,
                TrangThai = (bool?)model.TrangThai
            });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, false, await ExtractErrorAsync(resp, "Không thể cập nhật người dùng."));
            }

            var roleResp = await _http.PutAsJsonAsync($"api/nguoidung/{id}/phan-quyen", new { model.VaiTro });
            if (!roleResp.IsSuccessStatusCode)
            {
                return new(false, false, await ExtractErrorAsync(roleResp, "Không thể cập nhật vai trò người dùng."));
            }

            return new(true, true, null);
        }

        public async Task<GatewayResult<bool>> XoaNguoiDungAsync(int id)
        {
            var resp = await _http.DeleteAsync($"api/nguoidung/{id}");
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể xóa người dùng."));
        }

        // ======================== PHIM & THE LOAI ========================
        public async Task<List<Phim>> GetPhimsAsync(string? trangThai = null)
        {
            var url = string.IsNullOrWhiteSpace(trangThai)
                ? "api/phim"
                : $"api/phim?trangThai={Uri.EscapeDataString(trangThai)}";
            var list = await GetListAsync<PhimGatewayDto>(url);
            return list.Select(MapPhim).ToList();
        }

        public async Task<Phim?> GetPhimByIdAsync(int id)
        {
            var dto = await GetOrNullAsync<PhimGatewayDto>($"api/phim/{id}");
            return dto == null ? null : MapPhim(dto);
        }

        public async Task<GatewayResult<Phim>> ThemPhimAsync(Phim model, List<int>? theLoaiIds)
        {
            var resp = await _http.PostAsJsonAsync("api/phim", new
            {
                model.TenPhim,
                model.MoTa,
                model.DaoDien,
                model.DienVien,
                model.ThoiLuong,
                model.NgayKhoiChieu,
                model.NgayKetThuc,
                model.QuocGia,
                model.DoTuoi,
                model.Poster,
                model.Trailer,
                model.TrangThai,
                TheLoaiIds = theLoaiIds
            });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, null, await ExtractErrorAsync(resp, "Không thể thêm phim."));
            }

            var dto = await resp.Content.ReadFromJsonAsync<PhimGatewayDto>(JsonOpts);
            return new(true, dto == null ? null : MapPhim(dto), null);
        }

        public async Task<GatewayResult<bool>> CapNhatPhimAsync(int id, Phim model, List<int>? theLoaiIds)
        {
            var resp = await _http.PutAsJsonAsync($"api/phim/{id}", new
            {
                model.TenPhim,
                model.MoTa,
                model.DaoDien,
                model.DienVien,
                model.ThoiLuong,
                model.NgayKhoiChieu,
                model.NgayKetThuc,
                model.QuocGia,
                model.DoTuoi,
                model.Poster,
                model.Trailer,
                model.TrangThai,
                TheLoaiIds = theLoaiIds ?? new List<int>()
            });
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể cập nhật phim."));
        }

        public async Task<GatewayResult<bool>> XoaPhimAsync(int id)
        {
            var resp = await _http.DeleteAsync($"api/phim/{id}");
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể xóa phim."));
        }

        public async Task<List<TheLoai>> GetTheLoaisAsync()
        {
            var list = await GetListAsync<TheLoaiGatewayDto>("api/phim/the-loai");
            return list.Select(MapTheLoai).ToList();
        }

        public async Task<TheLoai?> GetTheLoaiByIdAsync(int id)
        {
            var dto = await GetOrNullAsync<TheLoaiGatewayDto>($"api/phim/the-loai/{id}");
            return dto == null ? null : MapTheLoai(dto);
        }

        public async Task<GatewayResult<TheLoai>> ThemTheLoaiAsync(string tenTheLoai)
        {
            var resp = await _http.PostAsJsonAsync("api/phim/the-loai", new { TenTheLoai = tenTheLoai });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, null, await ExtractErrorAsync(resp, "Không thể thêm thể loại."));
            }

            var dto = await resp.Content.ReadFromJsonAsync<TheLoaiGatewayDto>(JsonOpts);
            return new(true, dto == null ? null : MapTheLoai(dto), null);
        }

        public async Task<GatewayResult<bool>> CapNhatTheLoaiAsync(int id, string tenTheLoai)
        {
            var resp = await _http.PutAsJsonAsync($"api/phim/the-loai/{id}", new { TenTheLoai = tenTheLoai });
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể cập nhật thể loại."));
        }

        public async Task<GatewayResult<bool>> XoaTheLoaiAsync(int id)
        {
            var resp = await _http.DeleteAsync($"api/phim/the-loai/{id}");
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể xóa thể loại."));
        }

        // ======================== ĐẶT VÉ, THANH TOÁN & VÉ ĐIỆN TỬ ========================
        public async Task<List<DonDatVeAdmin>> GetDatVesAsync(string? trangThai = null)
        {
            var url = string.IsNullOrWhiteSpace(trangThai)
                ? "api/datve"
                : $"api/datve?trangThai={Uri.EscapeDataString(trangThai)}";
            var list = await GetListAsync<DonDatVeAdmin>(url);
            foreach (var d in list)
            {
                d.PosterPhim = NormalizePoster(d.PosterPhim);
            }
            return list;
        }

        public async Task<DonDatVeAdmin?> GetDatVeByIdAsync(int id)
        {
            var dto = await GetOrNullAsync<DonDatVeAdmin>($"api/datve/{id}");
            if (dto != null)
            {
                dto.PosterPhim = NormalizePoster(dto.PosterPhim);
            }
            return dto;
        }

        public async Task<GatewayResult<bool>> CapNhatTrangThaiDatVeAsync(int id, string trangThai)
        {
            var resp = await _http.PutAsJsonAsync($"api/datve/{id}/trang-thai", new { TrangThai = trangThai });
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể cập nhật trạng thái đơn đặt vé."));
        }

        public async Task<GatewayResult<bool>> HuyDonDatVeAsync(int id)
        {
            var resp = await _http.PostAsync($"api/datve/{id}/huy", null);
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể hủy đơn đặt vé."));
        }

        public async Task<GatewayResult<bool>> XoaDonDatVeAsync(int id)
        {
            var resp = await _http.DeleteAsync($"api/datve/{id}");
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể xóa đơn đặt vé."));
        }

        public async Task<ThanhToanAdmin?> GetThanhToanByDatVeIdAsync(int maDatVe)
        {
            return await GetOrNullAsync<ThanhToanAdmin>($"api/thanhtoan/datve/{maDatVe}");
        }

        public async Task<GatewayResult<bool>> XacNhanThanhToanTaiQuayAsync(DonDatVeAdmin datVe, string phuongThuc = "TienMatTaiRap")
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "api/thanhtoan/tao-giao-dich")
            {
                Content = JsonContent.Create(new
                {
                    MaDatVe = datVe.MaDatVe,
                    PhuongThuc = phuongThuc,
                    SoTien = datVe.TongTien
                })
            };
            req.Headers.TryAddWithoutValidation("X-Idempotency-Key", $"COUNTER-PAY-{datVe.MaDatVe}-{phuongThuc}");
            var resp = await _http.SendAsync(req);
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, false, await ExtractErrorAsync(resp, "Không thể xác nhận giao dịch thanh toán."));
            }

            // DichVuThanhToan (Node.js) đã tự động gọi gRPC sang DichVuDatVe (C#) để phát hành vé QR
            // và gọi gRPC sang DichVuThongBao (Node.js) để gửi thông báo cho khách hàng.
            return new(true, true, null);
        }

        public async Task<List<VeDienTuAdmin>> GetVeByDatVeIdAsync(int maDatVe)
        {
            return await GetListAsync<VeDienTuAdmin>($"api/vedientu/datve/{maDatVe}");
        }

        public async Task<GatewayResult<bool>> PhatHanhVeAsync(int maDatVe)
        {
            var resp = await _http.PostAsync($"api/vedientu/phat-hanh/{maDatVe}", null);
            return resp.IsSuccessStatusCode
                ? new(true, true, null)
                : new(false, false, await ExtractErrorAsync(resp, "Không thể phát hành vé điện tử."));
        }

        public async Task<KetQuaSoatVeAdmin?> SoatVeQRAsync(string maQR)
        {
            var resp = await _http.PostAsJsonAsync("api/vedientu/soat-ve", new { MaQR = maQR.Trim() });
            var result = await resp.Content.ReadFromJsonAsync<KetQuaSoatVeAdmin>(JsonOpts);
            if (result != null)
            {
                result.PosterPhim = NormalizePoster(result.PosterPhim);
            }
            return result;
        }

        // ======================== HTTP HELPERS ========================
        private async Task<List<T>> GetListAsync<T>(string url)
        {
            var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return new List<T>();
            return await resp.Content.ReadFromJsonAsync<List<T>>(JsonOpts) ?? new List<T>();
        }

        private async Task<T?> GetOrNullAsync<T>(string url) where T : class
        {
            var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadFromJsonAsync<T>(JsonOpts);
        }

        private static async Task<string> ExtractErrorAsync(HttpResponseMessage resp, string fallback)
        {
            var raw = await resp.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                {
                    return msg.GetString() ?? fallback;
                }
            }
            catch { }
            return fallback;
        }

        private static readonly string PosterCacheVersion = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();

        private static string? NormalizePoster(string? poster)
        {
            if (string.IsNullOrWhiteSpace(poster)) return null;
            var p = poster.Trim();
            if (p.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                p.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return p;
            }
            if (!p.StartsWith("/"))
            {
                p = "/" + p;
            }
            return p.Contains('?') ? p : $"{p}?v={PosterCacheVersion}";
        }

        // ======================== MAPPERS ========================
        private static NguoiDung MapNguoiDung(NguoiDungGatewayDto dto) => new()
        {
            MaNguoiDung = dto.MaNguoiDung,
            HoTen = dto.HoTen,
            Email = dto.Email,
            SoDienThoai = dto.SoDienThoai,
            VaiTro = dto.VaiTro,
            NgayTao = dto.NgayTao,
            TrangThai = dto.TrangThai
        };

        private static Phim MapPhim(PhimGatewayDto dto) => new()
        {
            MaPhim = dto.MaPhim,
            TenPhim = dto.TenPhim,
            MoTa = dto.MoTa,
            DaoDien = dto.DaoDien,
            DienVien = dto.DienVien,
            ThoiLuong = dto.ThoiLuong,
            NgayKhoiChieu = dto.NgayKhoiChieu,
            NgayKetThuc = dto.NgayKetThuc,
            QuocGia = dto.QuocGia,
            DoTuoi = dto.DoTuoi,
            Poster = NormalizePoster(dto.Poster),
            Trailer = dto.Trailer,
            TrangThai = dto.TrangThai,
            PhimTheLoais = dto.TheLoais.Count > 0
                ? dto.TheLoais.Select(t => new PhimTheLoai
                {
                    MaPhim = dto.MaPhim,
                    MaTheLoai = t.MaTheLoai,
                    TheLoai = new TheLoai { MaTheLoai = t.MaTheLoai, TenTheLoai = t.TenTheLoai }
                }).ToList()
                : dto.TheLoai.Select(ten => new PhimTheLoai
                {
                    MaPhim = dto.MaPhim,
                    TheLoai = new TheLoai { TenTheLoai = ten }
                }).ToList()
        };

        private static TheLoai MapTheLoai(TheLoaiGatewayDto dto) => new()
        {
            MaTheLoai = dto.MaTheLoai,
            TenTheLoai = dto.TenTheLoai,
            PhimTheLoais = Enumerable.Range(0, dto.SoLuongPhim).Select(_ => new PhimTheLoai { MaTheLoai = dto.MaTheLoai }).ToList()
        };

        // ======================== GATEWAY DTOs ========================
        private sealed class NguoiDungGatewayDto
        {
            public int MaNguoiDung { get; set; }
            public string HoTen { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string? SoDienThoai { get; set; }
            public string VaiTro { get; set; } = string.Empty;
            public DateTime NgayTao { get; set; }
            public bool TrangThai { get; set; }
        }

        private sealed class PhimGatewayDto
        {
            public int MaPhim { get; set; }
            public string TenPhim { get; set; } = string.Empty;
            public string? MoTa { get; set; }
            public string? DaoDien { get; set; }
            public string? DienVien { get; set; }
            public int ThoiLuong { get; set; }
            public DateTime? NgayKhoiChieu { get; set; }
            public DateTime? NgayKetThuc { get; set; }
            public string? QuocGia { get; set; }
            public string? DoTuoi { get; set; }
            public string? Poster { get; set; }
            public string? Trailer { get; set; }
            public string TrangThai { get; set; } = string.Empty;
            public List<string> TheLoai { get; set; } = new();
            public List<TheLoaiGatewayDto> TheLoais { get; set; } = new();
        }

        private sealed class TheLoaiGatewayDto
        {
            public int MaTheLoai { get; set; }
            public string TenTheLoai { get; set; } = string.Empty;
            public int SoLuongPhim { get; set; }
        }

        private sealed class DangNhapAdminResponseDto
        {
            public string? Message { get; set; }
            public string? Token { get; set; }
            public NguoiDungGatewayDto? Data { get; set; }
        }
    }
}
