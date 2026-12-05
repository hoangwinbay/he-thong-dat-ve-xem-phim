using System.Net.Http.Json;
using System.Text.Json;
using GiaoDienKhachHang.Models;

namespace GiaoDienKhachHang.Services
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

        public async Task<List<TheLoai>> GetTheLoaisAsync()
        {
            var list = await GetListAsync<TheLoaiGatewayDto>("api/phim/the-loai");
            return list.Select(t => new TheLoai
            {
                MaTheLoai = t.MaTheLoai,
                TenTheLoai = t.TenTheLoai
            }).ToList();
        }

        // ======================== RAP & PHONG CHIEU ========================
        public async Task<List<RapChieu>> GetRapsAsync()
        {
            var list = await GetListAsync<RapGatewayDto>("api/rap");
            return list.Select(r => new RapChieu
            {
                MaRap = r.MaRap,
                TenRap = r.TenRap,
                DiaChi = r.DiaChi,
                SoDienThoai = r.SoDienThoai,
                TrangThai = r.TrangThai,
                PhongChieus = r.PhongChieus.Select(p => new PhongChieu
                {
                    MaPhong = p.MaPhong,
                    MaRap = p.MaRap,
                    TenPhong = p.TenPhong,
                    LoaiPhong = p.LoaiPhong,
                    SoLuongGhe = p.SoLuongGhe
                }).ToList()
            }).ToList();
        }

        public async Task<Dictionary<int, PhongChieu>> GetPhongMapAsync()
        {
            var raps = await GetRapsAsync();
            var map = new Dictionary<int, PhongChieu>();
            foreach (var r in raps)
            {
                foreach (var p in r.PhongChieus)
                {
                    p.RapChieu = r;
                    map[p.MaPhong] = p;
                }
            }
            return map;
        }

        // ======================== SUAT CHIEU & GHE ========================
        public async Task<List<SuatChieu>> GetSuatChieusAsync(int? maPhim = null, string? trangThai = null)
        {
            var parts = new List<string>();
            if (maPhim.HasValue) parts.Add($"maPhim={maPhim.Value}");
            if (!string.IsNullOrWhiteSpace(trangThai)) parts.Add($"trangThai={Uri.EscapeDataString(trangThai)}");
            var url = parts.Count > 0 ? $"api/suatchieu?{string.Join("&", parts)}" : "api/suatchieu";

            var list = await GetListAsync<SuatChieuGatewayDto>(url);
            var phongMap = await GetPhongMapAsync();
            return list.Select(s => MapSuatChieu(s, phongMap)).ToList();
        }

        public async Task<SuatChieu?> GetSuatChieuByIdAsync(int id, bool includeGhe = false)
        {
            var dto = await GetOrNullAsync<SuatChieuGatewayDto>($"api/suatchieu/{id}");
            if (dto == null) return null;

            var phongMap = await GetPhongMapAsync();
            var sc = MapSuatChieu(dto, phongMap);

            if (includeGhe)
            {
                var soDo = await GetOrNullAsync<SoDoGheSuatChieuGatewayDto>($"api/ghe/suat-chieu/{id}");
                if (soDo != null)
                {
                    sc.GheSuatChieus = soDo.DanhSachGhe.Select(g => new GheSuatChieu
                    {
                        MaGheSuatChieu = g.MaGheSuatChieu,
                        MaSuatChieu = g.MaSuatChieu,
                        MaGhe = g.MaGhe,
                        GiaVe = g.GiaVe,
                        TrangThai = g.TrangThai,
                        ThoiGianHetHan = g.ThoiGianHetHan,
                        GheNgoi = new GheNgoi
                        {
                            MaGhe = g.MaGhe,
                            MaPhong = sc.MaPhong,
                            HangGhe = g.HangGhe,
                            SoGhe = g.SoGhe,
                            LoaiGhe = g.LoaiGhe,
                            TrangThai = true
                        }
                    }).ToList();
                }
            }

            return sc;
        }

        public async Task<List<GheSuatChieu>> GetGheSuatChieuBySuatAsync(int maSuatChieu)
        {
            var soDo = await GetOrNullAsync<SoDoGheSuatChieuGatewayDto>($"api/ghe/suat-chieu/{maSuatChieu}");
            if (soDo == null) return new List<GheSuatChieu>();

            return soDo.DanhSachGhe.Select(g => new GheSuatChieu
            {
                MaGheSuatChieu = g.MaGheSuatChieu,
                MaSuatChieu = g.MaSuatChieu,
                MaGhe = g.MaGhe,
                GiaVe = g.GiaVe,
                TrangThai = g.TrangThai,
                ThoiGianHetHan = g.ThoiGianHetHan,
                GheNgoi = new GheNgoi
                {
                    MaGhe = g.MaGhe,
                    HangGhe = g.HangGhe,
                    SoGhe = g.SoGhe,
                    LoaiGhe = g.LoaiGhe,
                    TrangThai = true
                }
            }).ToList();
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

        public async Task<GatewayResult<NguoiDung>> DangNhapAsync(string email, string matKhau)
        {
            var resp = await _http.PostAsJsonAsync("api/nguoidung/dang-nhap", new { Email = email, MatKhau = matKhau });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, null, await ExtractErrorAsync(resp, "Email hoặc mật khẩu không chính xác."));
            }

            var wrapper = await resp.Content.ReadFromJsonAsync<DangNhapResponseDto>(JsonOpts);
            if (wrapper?.Data == null)
            {
                return new(false, null, "Không đọc được thông tin tài khoản từ dịch vụ.");
            }
            return new(true, MapNguoiDung(wrapper.Data), null);
        }

        public async Task<GatewayResult<NguoiDung>> DangKyAsync(string hoTen, string email, string matKhau, string? soDienThoai)
        {
            var resp = await _http.PostAsJsonAsync("api/nguoidung/dang-ky", new
            {
                HoTen = hoTen,
                Email = email,
                MatKhau = matKhau,
                SoDienThoai = soDienThoai
            });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, null, await ExtractErrorAsync(resp, "Không thể đăng ký tài khoản."));
            }

            var dto = await resp.Content.ReadFromJsonAsync<NguoiDungGatewayDto>(JsonOpts);
            return new(true, dto == null ? null : MapNguoiDung(dto), null);
        }

        public async Task<GatewayResult<bool>> CapNhatNguoiDungAsync(int id, string hoTen, string? soDienThoai)
        {
            var resp = await _http.PutAsJsonAsync($"api/nguoidung/{id}", new { HoTen = hoTen, SoDienThoai = soDienThoai });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, false, await ExtractErrorAsync(resp, "Không thể cập nhật thông tin."));
            }
            return new(true, true, null);
        }

        public async Task<GatewayResult<bool>> DoiMatKhauAsync(int id, string matKhauCu, string matKhauMoi)
        {
            var resp = await _http.PutAsJsonAsync($"api/nguoidung/{id}/doi-mat-khau", new { MatKhauCu = matKhauCu, MatKhauMoi = matKhauMoi });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, false, await ExtractErrorAsync(resp, "Không thể đổi mật khẩu."));
            }
            return new(true, true, null);
        }

        // ======================== DAT VE ========================
        public async Task<List<DatVe>> GetDatVesAsync()
        {
            var list = await GetListAsync<DonDatVeGatewayDto>("api/datve");
            return list.Select(MapDatVe).ToList();
        }

        public async Task<List<DatVe>> GetDatVesByNguoiDungAsync(int maNguoiDung)
        {
            var list = await GetListAsync<DonDatVeGatewayDto>($"api/datve/nguoidung/{maNguoiDung}");
            return list.Select(MapDatVe).ToList();
        }

        public async Task<DatVe?> GetDatVeByIdAsync(int id)
        {
            var dto = await GetOrNullAsync<DonDatVeGatewayDto>($"api/datve/{id}");
            return dto == null ? null : MapDatVe(dto);
        }

        public async Task<GatewayResult<DatVe>> TaoDonDatVeAsync(int maNguoiDung, int maSuatChieu, List<int> danhSachMaGheSuatChieu)
        {
            var resp = await _http.PostAsJsonAsync("api/datve", new
            {
                MaNguoiDung = maNguoiDung,
                MaSuatChieu = maSuatChieu,
                DanhSachMaGheSuatChieu = danhSachMaGheSuatChieu
            });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, null, await ExtractErrorAsync(resp, "Không thể tạo đơn đặt vé."));
            }

            var dto = await resp.Content.ReadFromJsonAsync<DonDatVeGatewayDto>(JsonOpts);
            return new(true, dto == null ? null : MapDatVe(dto), null);
        }

        public async Task<GatewayResult<bool>> HuyDonDatVeAsync(int id)
        {
            var resp = await _http.PostAsync($"api/datve/{id}/huy", null);
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, false, await ExtractErrorAsync(resp, "Không thể hủy đơn đặt vé."));
            }
            return new(true, true, null);
        }

        // ======================== THANH TOAN ========================
        public async Task<ThanhToan?> GetThanhToanByIdAsync(int id)
        {
            var dto = await GetOrNullAsync<ThanhToanGatewayDto>($"api/thanhtoan/{id}");
            return dto == null ? null : MapThanhToan(dto);
        }

        public async Task<ThanhToan?> GetThanhToanByDatVeIdAsync(int maDatVe)
        {
            var dto = await GetOrNullAsync<ThanhToanGatewayDto>($"api/thanhtoan/datve/{maDatVe}");
            return dto == null ? null : MapThanhToan(dto);
        }

        public async Task<GatewayResult<KetQuaThanhToanGatewayDto>> TaoGiaoDichThanhToanAsync(int maDatVe, string phuongThuc, decimal? soTien = null)
        {
            var resp = await _http.PostAsJsonAsync("api/thanhtoan/tao-giao-dich", new
            {
                MaDatVe = maDatVe,
                PhuongThuc = phuongThuc,
                SoTien = soTien
            });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, null, await ExtractErrorAsync(resp, "Thanh toán thất bại."));
            }

            var dto = await resp.Content.ReadFromJsonAsync<KetQuaThanhToanGatewayDto>(JsonOpts);
            return new(true, dto, null);
        }

        // ======================== VE DIEN TU ========================
        public async Task<List<VeDienTu>> GetVeByDatVeIdAsync(int maDatVe)
        {
            var list = await GetListAsync<VeDienTuGatewayDto>($"api/vedientu/datve/{maDatVe}");
            return list.Select(MapVeDienTu).ToList();
        }

        public async Task<VeDienTu?> GetVeByIdAsync(int id)
        {
            var dto = await GetOrNullAsync<VeDienTuGatewayDto>($"api/vedientu/{id}");
            return dto == null ? null : MapVeDienTu(dto);
        }

        public async Task<GatewayResult<bool>> PhatHanhVeAsync(int maDatVe)
        {
            var resp = await _http.PostAsync($"api/vedientu/phat-hanh/{maDatVe}", null);
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, false, await ExtractErrorAsync(resp, "Không thể phát hành vé điện tử."));
            }
            return new(true, true, null);
        }

        // ======================== THONG BAO ========================
        public async Task<List<ThongBao>> GetThongBaosAsync(bool? daDoc = null)
        {
            var url = daDoc.HasValue ? $"api/thongbao?daDoc={daDoc.Value.ToString().ToLowerInvariant()}" : "api/thongbao";
            var list = await GetListAsync<ThongBaoGatewayDto>(url);
            return list.Select(MapThongBao).ToList();
        }

        public async Task<List<ThongBao>> GetThongBaosByNguoiDungAsync(int maNguoiDung)
        {
            var list = await GetListAsync<ThongBaoGatewayDto>($"api/thongbao/nguoidung/{maNguoiDung}");
            return list.Select(MapThongBao).ToList();
        }

        public async Task<ThongBao?> GetThongBaoByIdAsync(int id)
        {
            var dto = await GetOrNullAsync<ThongBaoGatewayDto>($"api/thongbao/{id}");
            return dto == null ? null : MapThongBao(dto);
        }

        public async Task<int> DemThongBaoChuaDocAsync(int maNguoiDung)
        {
            var res = await GetOrNullAsync<DemChuaDocResponseDto>($"api/thongbao/chua-doc/{maNguoiDung}");
            return res?.SoChuaDoc ?? 0;
        }

        public async Task<bool> GuiThongBaoAsync(int maNguoiDung, string tieuDe, string? noiDung)
        {
            var resp = await _http.PostAsJsonAsync("api/thongbao", new
            {
                MaNguoiDung = maNguoiDung,
                TieuDe = tieuDe,
                NoiDung = noiDung
            });
            return resp.IsSuccessStatusCode;
        }

        public async Task<bool> DanhDauDaDocAsync(int id)
        {
            var resp = await _http.PutAsync($"api/thongbao/{id}/doc", null);
            return resp.IsSuccessStatusCode;
        }

        public async Task<bool> DanhDauTatCaDaDocAsync(int maNguoiDung)
        {
            var resp = await _http.PutAsync($"api/thongbao/nguoidung/{maNguoiDung}/doc-tat-ca", null);
            return resp.IsSuccessStatusCode;
        }

        // ======================== DANH GIA PHIM ========================
        public async Task<List<DanhGiaPhim>> GetDanhGiaByPhimAsync(int maPhim)
        {
            var list = await GetListAsync<DanhGiaPhimGatewayDto>($"api/danhgia/phim/{maPhim}");
            return list.Select(d => new DanhGiaPhim
            {
                MaDanhGia = d.MaDanhGia,
                MaNguoiDung = d.MaNguoiDung,
                MaPhim = d.MaPhim,
                SoSao = d.SoSao,
                BinhLuan = d.BinhLuan,
                NgayDanhGia = d.NgayDanhGia,
                NguoiDung = new NguoiDung
                {
                    MaNguoiDung = d.MaNguoiDung,
                    HoTen = d.TenNguoiDung,
                    Email = d.EmailNguoiDung
                }
            }).ToList();
        }

        public async Task<GatewayResult<bool>> GuiDanhGiaAsync(int maNguoiDung, int maPhim, int soSao, string? binhLuan)
        {
            var resp = await _http.PostAsJsonAsync("api/danhgia", new
            {
                MaNguoiDung = maNguoiDung,
                MaPhim = maPhim,
                SoSao = soSao,
                BinhLuan = binhLuan
            });
            if (!resp.IsSuccessStatusCode)
            {
                return new(false, false, await ExtractErrorAsync(resp, "Không thể gửi đánh giá."));
            }
            return new(true, true, null);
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

        private static SuatChieu MapSuatChieu(SuatChieuGatewayDto dto, Dictionary<int, PhongChieu> phongMap)
        {
            phongMap.TryGetValue(dto.MaPhong, out var phong);
            return new SuatChieu
            {
                MaSuatChieu = dto.MaSuatChieu,
                MaPhim = dto.MaPhim,
                MaPhong = dto.MaPhong,
                NgayChieu = dto.NgayChieu,
                GioBatDau = dto.GioBatDau,
                GioKetThuc = dto.GioKetThuc,
                GiaVe = dto.GiaVe,
                TrangThai = dto.TrangThai,
                Phim = new Phim
                {
                    MaPhim = dto.MaPhim,
                    TenPhim = dto.TenPhim ?? "",
                    Poster = NormalizePoster(dto.PosterPhim),
                    DoTuoi = dto.DoTuoi,
                    ThoiLuong = dto.ThoiLuong
                },
                PhongChieu = phong ?? new PhongChieu
                {
                    MaPhong = dto.MaPhong,
                    TenPhong = dto.TenPhong ?? "",
                    LoaiPhong = dto.LoaiPhong
                }
            };
        }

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

        private static DatVe MapDatVe(DonDatVeGatewayDto dto) => new()
        {
            MaDatVe = dto.MaDatVe,
            MaNguoiDung = dto.MaNguoiDung,
            MaSuatChieu = dto.MaSuatChieu,
            NgayDat = dto.NgayDat,
            TongTien = dto.TongTien,
            TrangThai = dto.TrangThai,
            NguoiDung = new NguoiDung
            {
                MaNguoiDung = dto.MaNguoiDung,
                HoTen = dto.TenNguoiDung,
                Email = dto.EmailNguoiDung,
                SoDienThoai = dto.SoDienThoai
            },
            SuatChieu = new SuatChieu
            {
                MaSuatChieu = dto.MaSuatChieu,
                MaPhim = dto.MaPhim,
                NgayChieu = dto.NgayChieu,
                GioBatDau = dto.GioBatDau,
                GioKetThuc = dto.GioKetThuc,
                Phim = new Phim
                {
                    MaPhim = dto.MaPhim,
                    TenPhim = dto.TenPhim,
                    Poster = NormalizePoster(dto.PosterPhim)
                },
                PhongChieu = new PhongChieu
                {
                    TenPhong = dto.TenPhong,
                    RapChieu = new RapChieu { TenRap = dto.TenRap }
                }
            },
            ChiTietDatVes = dto.DanhSachGhe.Select(g => new ChiTietDatVe
            {
                MaChiTiet = g.MaChiTiet,
                MaDatVe = dto.MaDatVe,
                MaGheSuatChieu = g.MaGheSuatChieu,
                DonGia = g.DonGia,
                GheSuatChieu = new GheSuatChieu
                {
                    MaGheSuatChieu = g.MaGheSuatChieu,
                    MaSuatChieu = dto.MaSuatChieu,
                    MaGhe = g.MaGhe,
                    GiaVe = g.DonGia,
                    GheNgoi = new GheNgoi
                    {
                        MaGhe = g.MaGhe,
                        HangGhe = g.HangGhe,
                        SoGhe = g.SoGhe,
                        LoaiGhe = g.LoaiGhe
                    }
                }
            }).ToList()
        };

        private static ThanhToan MapThanhToan(ThanhToanGatewayDto dto) => new()
        {
            MaThanhToan = dto.MaThanhToan,
            MaDatVe = dto.MaDatVe,
            PhuongThuc = dto.PhuongThuc,
            MaGiaoDich = dto.MaGiaoDich,
            SoTien = dto.SoTien,
            NgayThanhToan = dto.NgayThanhToan,
            TrangThai = dto.TrangThai
        };

        private static VeDienTu MapVeDienTu(VeDienTuGatewayDto dto) => new()
        {
            MaVe = dto.MaVe,
            MaChiTiet = dto.MaChiTiet,
            MaQR = dto.MaQR,
            NgayPhatHanh = dto.NgayPhatHanh,
            TrangThai = dto.TrangThai,
            NgaySuDung = dto.NgaySuDung,
            ChiTietDatVe = new ChiTietDatVe
            {
                MaChiTiet = dto.MaChiTiet,
                MaDatVe = dto.MaDatVe,
                DonGia = dto.GiaVe,
                DatVe = new DatVe
                {
                    MaDatVe = dto.MaDatVe,
                    NguoiDung = new NguoiDung
                    {
                        HoTen = dto.TenKhachHang,
                        Email = dto.EmailKhachHang,
                        SoDienThoai = dto.SoDienThoai
                    },
                    SuatChieu = new SuatChieu
                    {
                        NgayChieu = dto.NgayChieu,
                        GioBatDau = dto.GioBatDau,
                        GioKetThuc = dto.GioKetThuc,
                        Phim = new Phim
                        {
                            TenPhim = dto.TenPhim,
                            Poster = NormalizePoster(dto.PosterPhim),
                            DoTuoi = dto.DoTuoi,
                            ThoiLuong = dto.ThoiLuong
                        },
                        PhongChieu = new PhongChieu
                        {
                            TenPhong = dto.TenPhong,
                            RapChieu = new RapChieu
                            {
                                TenRap = dto.TenRap,
                                DiaChi = dto.DiaChiRap
                            }
                        }
                    }
                },
                GheSuatChieu = new GheSuatChieu
                {
                    GiaVe = dto.GiaVe,
                    GheNgoi = new GheNgoi
                    {
                        HangGhe = dto.HangGhe,
                        SoGhe = dto.SoGhe,
                        LoaiGhe = dto.LoaiGhe
                    }
                }
            }
        };

        private static ThongBao MapThongBao(ThongBaoGatewayDto dto) => new()
        {
            MaThongBao = dto.MaThongBao,
            MaNguoiDung = dto.MaNguoiDung,
            TieuDe = dto.TieuDe,
            NoiDung = dto.NoiDung,
            NgayGui = dto.NgayGui,
            DaDoc = dto.DaDoc,
            NguoiDung = new NguoiDung
            {
                MaNguoiDung = dto.MaNguoiDung,
                HoTen = dto.TenNguoiDung,
                Email = dto.EmailNguoiDung
            }
        };

        // ======================== GATEWAY DTOs ========================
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
        }

        private sealed class RapGatewayDto
        {
            public int MaRap { get; set; }
            public string TenRap { get; set; } = string.Empty;
            public string? DiaChi { get; set; }
            public string? SoDienThoai { get; set; }
            public bool TrangThai { get; set; }
            public List<PhongGatewayDto> PhongChieus { get; set; } = new();
        }

        private sealed class PhongGatewayDto
        {
            public int MaPhong { get; set; }
            public int MaRap { get; set; }
            public string TenPhong { get; set; } = string.Empty;
            public string? LoaiPhong { get; set; }
            public int? SoLuongGhe { get; set; }
        }

        private sealed class SuatChieuGatewayDto
        {
            public int MaSuatChieu { get; set; }
            public int MaPhim { get; set; }
            public string? TenPhim { get; set; }
            public string? PosterPhim { get; set; }
            public string? DoTuoi { get; set; }
            public int ThoiLuong { get; set; }
            public int MaPhong { get; set; }
            public string? TenPhong { get; set; }
            public string? LoaiPhong { get; set; }
            public DateTime NgayChieu { get; set; }
            public TimeSpan GioBatDau { get; set; }
            public TimeSpan GioKetThuc { get; set; }
            public decimal GiaVe { get; set; }
            public string TrangThai { get; set; } = string.Empty;
        }

        private sealed class SoDoGheSuatChieuGatewayDto
        {
            public List<GheSuatChieuGatewayDto> DanhSachGhe { get; set; } = new();
        }

        private sealed class GheSuatChieuGatewayDto
        {
            public int MaGheSuatChieu { get; set; }
            public int MaSuatChieu { get; set; }
            public int MaGhe { get; set; }
            public string HangGhe { get; set; } = string.Empty;
            public int SoGhe { get; set; }
            public string LoaiGhe { get; set; } = string.Empty;
            public decimal GiaVe { get; set; }
            public string TrangThai { get; set; } = string.Empty;
            public DateTime? ThoiGianHetHan { get; set; }
        }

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

        private sealed class DangNhapResponseDto
        {
            public NguoiDungGatewayDto? Data { get; set; }
        }

        private sealed class DonDatVeGatewayDto
        {
            public int MaDatVe { get; set; }
            public int MaNguoiDung { get; set; }
            public string TenNguoiDung { get; set; } = string.Empty;
            public string EmailNguoiDung { get; set; } = string.Empty;
            public string? SoDienThoai { get; set; }
            public int MaSuatChieu { get; set; }
            public int MaPhim { get; set; }
            public string TenPhim { get; set; } = string.Empty;
            public string? PosterPhim { get; set; }
            public string TenRap { get; set; } = string.Empty;
            public string TenPhong { get; set; } = string.Empty;
            public DateTime NgayChieu { get; set; }
            public TimeSpan GioBatDau { get; set; }
            public TimeSpan GioKetThuc { get; set; }
            public DateTime NgayDat { get; set; }
            public decimal TongTien { get; set; }
            public string TrangThai { get; set; } = string.Empty;
            public List<ChiTietGheGatewayDto> DanhSachGhe { get; set; } = new();
        }

        private sealed class ChiTietGheGatewayDto
        {
            public int MaChiTiet { get; set; }
            public int MaGheSuatChieu { get; set; }
            public int MaGhe { get; set; }
            public string HangGhe { get; set; } = string.Empty;
            public int SoGhe { get; set; }
            public string LoaiGhe { get; set; } = string.Empty;
            public decimal DonGia { get; set; }
        }

        private sealed class ThanhToanGatewayDto
        {
            public int MaThanhToan { get; set; }
            public int MaDatVe { get; set; }
            public string PhuongThuc { get; set; } = string.Empty;
            public string? MaGiaoDich { get; set; }
            public decimal SoTien { get; set; }
            public DateTime NgayThanhToan { get; set; }
            public string TrangThai { get; set; } = string.Empty;
        }

        public sealed class KetQuaThanhToanGatewayDto
        {
            public bool ThanhCong { get; set; }
            public string ThongBao { get; set; } = string.Empty;
            public int MaThanhToan { get; set; }
            public string? MaGiaoDich { get; set; }
            public int MaDatVe { get; set; }
            public decimal SoTien { get; set; }
            public string PhuongThuc { get; set; } = string.Empty;
            public DateTime NgayThanhToan { get; set; }
        }

        private sealed class VeDienTuGatewayDto
        {
            public int MaVe { get; set; }
            public int MaChiTiet { get; set; }
            public int MaDatVe { get; set; }
            public string MaQR { get; set; } = string.Empty;
            public DateTime NgayPhatHanh { get; set; }
            public string TrangThai { get; set; } = string.Empty;
            public DateTime? NgaySuDung { get; set; }
            public string TenKhachHang { get; set; } = string.Empty;
            public string EmailKhachHang { get; set; } = string.Empty;
            public string? SoDienThoai { get; set; }
            public string TenPhim { get; set; } = string.Empty;
            public string? PosterPhim { get; set; }
            public string? DoTuoi { get; set; }
            public int ThoiLuong { get; set; }
            public string TenRap { get; set; } = string.Empty;
            public string? DiaChiRap { get; set; }
            public string TenPhong { get; set; } = string.Empty;
            public DateTime NgayChieu { get; set; }
            public TimeSpan GioBatDau { get; set; }
            public TimeSpan GioKetThuc { get; set; }
            public string HangGhe { get; set; } = string.Empty;
            public int SoGhe { get; set; }
            public string LoaiGhe { get; set; } = string.Empty;
            public decimal GiaVe { get; set; }
        }

        private sealed class ThongBaoGatewayDto
        {
            public int MaThongBao { get; set; }
            public int MaNguoiDung { get; set; }
            public string TenNguoiDung { get; set; } = string.Empty;
            public string EmailNguoiDung { get; set; } = string.Empty;
            public string TieuDe { get; set; } = string.Empty;
            public string? NoiDung { get; set; }
            public DateTime NgayGui { get; set; }
            public bool DaDoc { get; set; }
        }

        private sealed class DemChuaDocResponseDto
        {
            public int SoChuaDoc { get; set; }
        }

        private sealed class DanhGiaPhimGatewayDto
        {
            public int MaDanhGia { get; set; }
            public int MaNguoiDung { get; set; }
            public string TenNguoiDung { get; set; } = string.Empty;
            public string EmailNguoiDung { get; set; } = string.Empty;
            public int MaPhim { get; set; }
            public int SoSao { get; set; }
            public string? BinhLuan { get; set; }
            public DateTime NgayDanhGia { get; set; }
        }
    }
}
