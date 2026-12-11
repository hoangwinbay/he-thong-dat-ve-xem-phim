using CineGo.Grpc.SuatChieu;
using DichVuDatVe.DTOs;
using DichVuDatVe.Models;
using DichVuDatVe.Repositories;
using Grpc.Core;

namespace DichVuDatVe.Services
{
    public class DatVeService : IDatVeService
    {
        private readonly IDatVeRepository _repo;
        private readonly SuatChieuGrpc.SuatChieuGrpcClient _suatChieuGrpc;
        private readonly ILogger<DatVeService> _logger;

        private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
        {
            "ChoThanhToan", "DaThanhToan", "DaHuy", "HetHan"
        };

        private static readonly Dictionary<string, HashSet<string>> AllowedTransitions = new(StringComparer.Ordinal)
        {
            ["ChoThanhToan"] = new(StringComparer.Ordinal) { "DaThanhToan", "DaHuy", "HetHan" },
            ["DaThanhToan"] = new(StringComparer.Ordinal) { "DaHuy" },
            ["DaHuy"] = new(StringComparer.Ordinal),
            ["HetHan"] = new(StringComparer.Ordinal)
        };

        public DatVeService(
            IDatVeRepository repo,
            SuatChieuGrpc.SuatChieuGrpcClient suatChieuGrpc,
            ILogger<DatVeService> logger)
        {
            _repo = repo;
            _suatChieuGrpc = suatChieuGrpc;
            _logger = logger;
        }

        private async Task<T> CallSuatChieuGrpcWithRetryAsync<T>(
            Func<DateTime, Task<T>> rpcCall,
            string operationName,
            string? correlationId)
        {
            const int maxRetries = 2;
            int[] backoffMs = { 200, 500 };

            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                try
                {
                    var deadline = DateTime.UtcNow.AddSeconds(6);
                    return await rpcCall(deadline);
                }
                catch (RpcException ex) when (
                    (ex.StatusCode == StatusCode.Unavailable || ex.StatusCode == StatusCode.DeadlineExceeded) &&
                    attempt < maxRetries)
                {
                    int delay = backoffMs[attempt];
                    _logger.LogWarning(
                        "[CorrelationId={CorrelationId}] [Retry {Attempt}/{Max}] gRPC C#->Python {Op} gặp lỗi kết nối/timeout ({Code}). Thử lại sau {Delay}ms...",
                        correlationId ?? "-", attempt + 1, maxRetries, operationName, ex.StatusCode, delay);
                    await Task.Delay(delay);
                }
            }

            // Không bao giờ tới đây, nhưng làm fallback an toàn cho trình biên dịch
            return await rpcCall(DateTime.UtcNow.AddSeconds(6));
        }

        public async Task<DonDatVeDTO> TaoDonDatVeAsync(TaoDonDatVeDTO dto, string? correlationId = null)
        {
            if (dto.MaNguoiDung <= 0 || dto.MaSuatChieu <= 0)
            {
                throw new BusinessRuleException(400, "INVALID_BOOKING_INPUT",
                    "Mã người dùng và mã suất chiếu phải là số nguyên dương.");
            }
            if (dto.DanhSachMaGheSuatChieu == null || dto.DanhSachMaGheSuatChieu.Count == 0)
            {
                throw new BusinessRuleException(400, "EMPTY_SEATS",
                    "Vui lòng chọn ít nhất 1 ghế để đặt vé.");
            }
            if (dto.DanhSachMaGheSuatChieu.Count > 8)
            {
                throw new BusinessRuleException(400, "MAX_SEATS_EXCEEDED",
                    "Mỗi đơn đặt vé chỉ được phép chọn tối đa 8 ghế.");
            }
            if (dto.DanhSachMaGheSuatChieu.Distinct().Count() != dto.DanhSachMaGheSuatChieu.Count)
            {
                throw new BusinessRuleException(400, "DUPLICATE_SEATS_IN_REQUEST",
                    "Danh sách ghế gửi lên chứa mã ghế bị trùng lặp.");
            }

            // BƯỚC 1 (gRPC Liên dịch vụ C# -> Python :6053 có Bounded Conditional Retry):
            var giuReq = new GiuGheRequest
            {
                MaSuatChieu = dto.MaSuatChieu,
                SoPhutGiu = 10,
                CorrelationId = correlationId ?? string.Empty
            };
            giuReq.DanhSachMaGheSuatChieu.AddRange(dto.DanhSachMaGheSuatChieu);

            _logger.LogInformation(
                "[CorrelationId={CorrelationId}] [gRPC C#->Python] Gọi SuatChieuGrpc.KiemTraVaGiuGhe cho suất #{Suat} ({Count} ghế)",
                correlationId ?? "-", dto.MaSuatChieu, dto.DanhSachMaGheSuatChieu.Count);

            var giuReply = await CallSuatChieuGrpcWithRetryAsync(
                deadline => _suatChieuGrpc.KiemTraVaGiuGheAsync(giuReq, deadline: deadline).ResponseAsync,
                "KiemTraVaGiuGhe",
                correlationId);

            if (!giuReply.ThanhCong)
            {
                // Lỗi nghiệp vụ (ghế đã bị người khác giữ/đặt hoặc không tồn tại) -> KHÔNG retry
                throw new BusinessRuleException(400, "SEAT_UNAVAILABLE", giuReply.ThongBao);
            }

            // BƯỚC 2: Khởi tạo đơn đặt vé ChoThanhToan trên miền dữ liệu của DichVuDatVe
            decimal tongTien = giuReply.DanhSachGhe.Sum(g => (decimal)g.GiaVe);
            var donDatVe = new DatVe
            {
                MaNguoiDung = dto.MaNguoiDung,
                MaSuatChieu = dto.MaSuatChieu,
                NgayDat = DateTime.Now,
                TongTien = tongTien,
                TrangThai = "ChoThanhToan"
            };

            foreach (var g in giuReply.DanhSachGhe)
            {
                donDatVe.ChiTietDatVes.Add(new ChiTietDatVe
                {
                    MaGheSuatChieu = g.MaGheSuatChieu,
                    DonGia = (decimal)g.GiaVe
                });
            }

            try
            {
                await _repo.CreateAsync(donDatVe);
            }
            catch (Exception ex)
            {
                // Xử lý bù (Saga Compensation): nếu lưu đơn thất bại sau khi đã khóa ghế bên Python, lập tức gọi gRPC nhả ghế về Trong
                _logger.LogWarning(ex,
                    "[CorrelationId={CorrelationId}] [Compensation] Tạo đơn thất bại sau khi đã khóa ghế -> Gọi gRPC trả ghế về Trong!",
                    correlationId ?? "-");
                try
                {
                    var compReq = new CapNhatTrangThaiGheRequest
                    {
                        TrangThaiMoi = "Trong",
                        CorrelationId = correlationId ?? string.Empty
                    };
                    compReq.DanhSachMaGheSuatChieu.AddRange(dto.DanhSachMaGheSuatChieu);
                    await CallSuatChieuGrpcWithRetryAsync(
                        deadline => _suatChieuGrpc.CapNhatTrangThaiGheAsync(compReq, deadline: deadline).ResponseAsync,
                        "CompensateSeatHold",
                        correlationId);
                }
                catch { }
                throw;
            }

            var created = await _repo.GetByIdAsync(donDatVe.MaDatVe);
            _logger.LogInformation(
                "[CorrelationId={CorrelationId}] [DichVuDatVe] Khởi tạo thành công đơn #{MaDatVe} trạng thái ChoThanhToan, Tổng={TongTien}",
                correlationId ?? "-", donDatVe.MaDatVe, tongTien);
            return MapToDTO(created!);
        }

        public async Task<DonDatVeDTO?> GetByIdAsync(int id)
        {
            var datVe = await _repo.GetByIdAsync(id);
            return datVe == null ? null : MapToDTO(datVe);
        }

        public async Task<List<DonDatVeDTO>> GetAllAsync(string? trangThai = null, int? maSuatChieu = null)
        {
            var list = await _repo.GetAllAsync(trangThai, maSuatChieu);
            return list.Select(MapToDTO).ToList();
        }

        public async Task<List<DonDatVeDTO>> GetByNguoiDungAsync(int maNguoiDung)
        {
            var list = await _repo.GetByNguoiDungAsync(maNguoiDung);
            return list.Select(MapToDTO).ToList();
        }

        public async Task<bool> CapNhatTrangThaiAsync(int id, string trangThai, string? correlationId = null)
        {
            if (!ValidStatuses.Contains(trangThai))
            {
                throw new BusinessRuleException(400, "INVALID_ORDER_STATUS",
                    $"Trạng thái '{trangThai}' không hợp lệ. Chỉ chấp nhận: ChoThanhToan, DaThanhToan, DaHuy, HetHan.");
            }

            var datVe = await _repo.GetByIdAsync(id);
            if (datVe == null) return false;

            // Cho phép giữ nguyên trạng thái nếu idempotent trừ khi cố tình thanh toán lại
            if (string.Equals(datVe.TrangThai, trangThai, StringComparison.Ordinal))
            {
                return true;
            }

            if (!AllowedTransitions.TryGetValue(datVe.TrangThai, out var allowedNext) || !allowedNext.Contains(trangThai))
            {
                throw new BusinessRuleException(409, "INVALID_STATE_TRANSITION",
                    $"Vi phạm máy trạng thái đơn vé #{id}: Không thể chuyển từ '{datVe.TrangThai}' sang '{trangThai}'.");
            }

            var oldState = datVe.TrangThai;
            datVe.TrangThai = trangThai;
            var seatIds = datVe.ChiTietDatVes.Select(ct => ct.MaGheSuatChieu).ToList();

            if (trangThai == "DaThanhToan" && seatIds.Any())
            {
                var capNhatReq = new CapNhatTrangThaiGheRequest
                {
                    TrangThaiMoi = "DaDat",
                    CorrelationId = correlationId ?? string.Empty
                };
                capNhatReq.DanhSachMaGheSuatChieu.AddRange(seatIds);
                await CallSuatChieuGrpcWithRetryAsync(
                    deadline => _suatChieuGrpc.CapNhatTrangThaiGheAsync(capNhatReq, deadline: deadline).ResponseAsync,
                    "CapNhatTrangThaiGhe(DaDat)",
                    correlationId);
            }
            else if (trangThai == "DaHuy" || trangThai == "HetHan")
            {
                if (seatIds.Any())
                {
                    var capNhatReq = new CapNhatTrangThaiGheRequest
                    {
                        TrangThaiMoi = "Trong",
                        CorrelationId = correlationId ?? string.Empty
                    };
                    capNhatReq.DanhSachMaGheSuatChieu.AddRange(seatIds);
                    await CallSuatChieuGrpcWithRetryAsync(
                        deadline => _suatChieuGrpc.CapNhatTrangThaiGheAsync(capNhatReq, deadline: deadline).ResponseAsync,
                        "CapNhatTrangThaiGhe(Trong)",
                        correlationId);
                }

                var ves = await _repo.GetVeByDatVeIdAsync(id);
                foreach (var v in ves)
                {
                    v.TrangThai = "DaHuy";
                    await _repo.UpdateVeAsync(v);
                }
            }

            await _repo.UpdateAsync(datVe);
            _logger.LogInformation(
                "[CorrelationId={CorrelationId}] [StateMachine] Đơn #{Id}: {OldState} -> {NewState}",
                correlationId ?? "-", id, oldState, trangThai);
            return true;
        }

        public async Task<bool> HuyDonDatVeAsync(int id, string? correlationId = null)
            => await CapNhatTrangThaiAsync(id, "DaHuy", correlationId);

        public async Task<bool> GiaHanGiuGheAsync(int id, string? correlationId = null)
        {
            var datVe = await _repo.GetByIdAsync(id);
            if (datVe == null) return false;

            if (datVe.TrangThai != "ChoThanhToan")
            {
                throw new BusinessRuleException(409, "CANNOT_EXTEND_ORDER",
                    $"Chỉ có thể gia hạn giữ ghế khi đơn ở trạng thái 'ChoThanhToan' (trạng thái hiện tại: '{datVe.TrangThai}').");
            }

            var seatIds = datVe.ChiTietDatVes.Select(ct => ct.MaGheSuatChieu).ToList();
            if (seatIds.Any())
            {
                var req = new CapNhatTrangThaiGheRequest
                {
                    TrangThaiMoi = "GiaHan",
                    CorrelationId = correlationId ?? string.Empty
                };
                req.DanhSachMaGheSuatChieu.AddRange(seatIds);
                await CallSuatChieuGrpcWithRetryAsync(
                    deadline => _suatChieuGrpc.CapNhatTrangThaiGheAsync(req, deadline: deadline).ResponseAsync,
                    "CapNhatTrangThaiGhe(GiaHan)",
                    correlationId);
            }

            _logger.LogInformation("[CorrelationId={CorrelationId}] [GiaHan] Gia hạn giữ {Count} ghế cho đơn #{Id} thêm 5 phút.",
                correlationId ?? "-", seatIds.Count, id);
            return true;
        }

        public async Task<bool> DeleteAsync(int id, string? correlationId = null)
        {
            var datVe = await _repo.GetByIdAsync(id);
            if (datVe == null) return false;

            if (datVe.TrangThai != "DaHuy")
            {
                var seatIds = datVe.ChiTietDatVes.Select(ct => ct.MaGheSuatChieu).ToList();
                if (seatIds.Any())
                {
                    var capNhatReq = new CapNhatTrangThaiGheRequest
                    {
                        TrangThaiMoi = "Trong",
                        CorrelationId = correlationId ?? string.Empty
                    };
                    capNhatReq.DanhSachMaGheSuatChieu.AddRange(seatIds);
                    await CallSuatChieuGrpcWithRetryAsync(
                        deadline => _suatChieuGrpc.CapNhatTrangThaiGheAsync(capNhatReq, deadline: deadline).ResponseAsync,
                        "CapNhatTrangThaiGhe(Delete)",
                        correlationId);
                }
            }

            await _repo.DeleteAsync(datVe);
            return true;
        }

        // ================= VÉ ĐIỆN TỬ =================
        public async Task<List<VeDienTuDTO>> PhatHanhVeChoDonDatVeAsync(int maDatVe, string? correlationId = null)
        {
            var datVe = await _repo.GetByIdAsync(maDatVe);
            if (datVe == null)
                throw new KeyNotFoundException($"Không tìm thấy đơn đặt vé #{maDatVe}");

            if (datVe.TrangThai != "DaThanhToan")
            {
                throw new BusinessRuleException(409, "ORDER_NOT_PAID",
                    $"Không thể phát hành vé QR cho đơn #{maDatVe} vì trạng thái hiện tại là '{datVe.TrangThai}' (yêu cầu 'DaThanhToan').");
            }

            var existing = await _repo.GetVeByDatVeIdAsync(maDatVe);
            if (existing.Any())
                return existing.Select(MapVeToDTO).ToList();

            var newTickets = new List<VeDienTu>();
            foreach (var ct in datVe.ChiTietDatVes)
            {
                var ghe = ct.GheSuatChieu?.GheNgoi;
                var seatTag = ghe != null ? $"{ghe.HangGhe.Trim()}{ghe.SoGhe}" : ct.MaChiTiet.ToString();
                var qrCode = $"CINEGO-{maDatVe}-{ct.MaChiTiet}-{seatTag}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
                newTickets.Add(new VeDienTu
                {
                    MaChiTiet = ct.MaChiTiet,
                    MaQR = qrCode,
                    NgayPhatHanh = DateTime.Now,
                    TrangThai = "ChuaSuDung"
                });
            }

            await _repo.CreateVeRangeAsync(newTickets);
            var created = await _repo.GetVeByDatVeIdAsync(maDatVe);
            _logger.LogInformation(
                "[CorrelationId={CorrelationId}] [VeDienTu] Phát hành {Count} vé QR cho đơn #{MaDatVe}",
                correlationId ?? "-", created.Count, maDatVe);
            return created.Select(MapVeToDTO).ToList();
        }

        public async Task<KetQuaSoatVeDTO> KiemTraVaSoatVeAsync(string maQR)
        {
            if (string.IsNullOrWhiteSpace(maQR))
                return new KetQuaSoatVeDTO { HopLe = false, ThongBao = "Mã QR hoặc mã vé không hợp lệ!" };

            var ticket = await _repo.GetVeByMaQRAsync(maQR.Trim());
            if (ticket == null)
                return new KetQuaSoatVeDTO { HopLe = false, ThongBao = "Không tìm thấy vé điện tử khớp với mã QR này!" };

            var ct = ticket.ChiTietDatVe;
            var dv = ct?.DatVe;
            var sc = dv?.SuatChieu;
            var pc = sc?.PhongChieu;
            var phim = sc?.Phim;
            var ghe = ct?.GheSuatChieu?.GheNgoi;

            var result = new KetQuaSoatVeDTO
            {
                MaVe = ticket.MaVe,
                MaQR = ticket.MaQR,
                TrangThai = ticket.TrangThai,
                NgaySuDung = ticket.NgaySuDung,
                MaDatVe = dv?.MaDatVe ?? 0,
                TenKhachHang = dv?.NguoiDung?.HoTen ?? "Khách hàng",
                SoDienThoai = dv?.NguoiDung?.SoDienThoai,
                TenPhim = phim?.TenPhim ?? "N/A",
                PosterPhim = phim?.Poster,
                TenPhong = pc?.TenPhong ?? "N/A",
                NgayChieu = sc?.NgayChieu ?? DateTime.MinValue,
                GioBatDau = sc?.GioBatDau ?? TimeSpan.Zero,
                ViTriGhe = ghe != null ? $"{ghe.HangGhe.Trim()}{ghe.SoGhe}" : "N/A",
                LoaiGhe = ghe?.LoaiGhe ?? "Thuong",
                GiaVe = ct?.DonGia ?? 0
            };

            if (ticket.TrangThai == "DaHuy")
            {
                result.HopLe = false;
                result.ThongBao = "Vé này đã bị hủy!";
                return result;
            }
            if (ticket.TrangThai == "DaSuDung")
            {
                result.HopLe = false;
                result.ThongBao = $"Vé đã được soát vào lúc {ticket.NgaySuDung:HH:mm dd/MM/yyyy}!";
                return result;
            }

            ticket.TrangThai = "DaSuDung";
            ticket.NgaySuDung = DateTime.Now;
            await _repo.UpdateVeAsync(ticket);

            result.HopLe = true;
            result.TrangThai = "DaSuDung";
            result.NgaySuDung = ticket.NgaySuDung;
            result.ThongBao = "Soát vé thành công! Mời quý khách vào phòng chiếu CineGo.";
            return result;
        }

        public async Task<VeDienTuDTO?> GetVeByIdAsync(int id)
        {
            var v = await _repo.GetVeByIdAsync(id);
            return v == null ? null : MapVeToDTO(v);
        }

        public async Task<VeDienTuDTO?> GetVeByMaQRAsync(string maQR)
        {
            var v = await _repo.GetVeByMaQRAsync(maQR);
            return v == null ? null : MapVeToDTO(v);
        }

        public async Task<List<VeDienTuDTO>> GetVeByDatVeIdAsync(int maDatVe)
        {
            var list = await _repo.GetVeByDatVeIdAsync(maDatVe);
            return list.Select(MapVeToDTO).ToList();
        }

        public async Task<List<VeDienTuDTO>> GetAllVeAsync(string? trangThai = null)
        {
            var list = await _repo.GetAllVeAsync(trangThai);
            return list.Select(MapVeToDTO).ToList();
        }

        public async Task<bool> HuyVeAsync(int id)
        {
            var v = await _repo.GetVeByIdAsync(id);
            if (v == null) return false;
            if (v.TrangThai == "DaSuDung")
            {
                throw new BusinessRuleException(409, "TICKET_ALREADY_USED",
                    "Không thể hủy vé đã được quét soát vào phòng chiếu.");
            }
            v.TrangThai = "DaHuy";
            await _repo.UpdateVeAsync(v);
            return true;
        }

        private static DonDatVeDTO MapToDTO(DatVe dv)
        {
            return new DonDatVeDTO
            {
                MaDatVe = dv.MaDatVe,
                MaNguoiDung = dv.MaNguoiDung,
                TenNguoiDung = dv.NguoiDung?.HoTen ?? "Khách hàng",
                EmailNguoiDung = dv.NguoiDung?.Email ?? "",
                SoDienThoai = dv.NguoiDung?.SoDienThoai,
                MaSuatChieu = dv.MaSuatChieu,
                MaPhim = dv.SuatChieu?.MaPhim ?? 0,
                TenPhim = dv.SuatChieu?.Phim?.TenPhim ?? "Phim",
                PosterPhim = dv.SuatChieu?.Phim?.Poster,
                TenPhong = dv.SuatChieu?.PhongChieu?.TenPhong ?? "Phòng chiếu CineGo",
                NgayChieu = dv.SuatChieu?.NgayChieu ?? DateTime.Today,
                GioBatDau = dv.SuatChieu?.GioBatDau ?? TimeSpan.Zero,
                GioKetThuc = dv.SuatChieu?.GioKetThuc ?? TimeSpan.Zero,
                NgayDat = dv.NgayDat,
                TongTien = dv.TongTien,
                TrangThai = dv.TrangThai,
                DanhSachGhe = dv.ChiTietDatVes.Select(ct => new ChiTietGheDatDTO
                {
                    MaChiTiet = ct.MaChiTiet,
                    MaGheSuatChieu = ct.MaGheSuatChieu,
                    MaGhe = ct.GheSuatChieu?.MaGhe ?? 0,
                    HangGhe = ct.GheSuatChieu?.GheNgoi?.HangGhe?.Trim() ?? "",
                    SoGhe = ct.GheSuatChieu?.GheNgoi?.SoGhe ?? 0,
                    LoaiGhe = ct.GheSuatChieu?.GheNgoi?.LoaiGhe ?? "Thuong",
                    DonGia = ct.DonGia
                }).ToList()
            };
        }

        private static VeDienTuDTO MapVeToDTO(VeDienTu v)
        {
            var ct = v.ChiTietDatVe;
            var dv = ct?.DatVe;
            var sc = dv?.SuatChieu;
            var pc = sc?.PhongChieu;
            var phim = sc?.Phim;
            var ghe = ct?.GheSuatChieu?.GheNgoi;

            return new VeDienTuDTO
            {
                MaVe = v.MaVe,
                MaChiTiet = v.MaChiTiet,
                MaDatVe = dv?.MaDatVe ?? 0,
                MaQR = v.MaQR,
                NgayPhatHanh = v.NgayPhatHanh,
                TrangThai = v.TrangThai,
                NgaySuDung = v.NgaySuDung,
                TenKhachHang = dv?.NguoiDung?.HoTen ?? "Khách hàng",
                EmailKhachHang = dv?.NguoiDung?.Email ?? "",
                SoDienThoai = dv?.NguoiDung?.SoDienThoai,
                TenPhim = phim?.TenPhim ?? "Phim",
                PosterPhim = phim?.Poster,
                DoTuoi = phim?.DoTuoi,
                ThoiLuong = phim?.ThoiLuong ?? 0,
                TenPhong = pc?.TenPhong ?? "Phòng chiếu CineGo",
                NgayChieu = sc?.NgayChieu ?? DateTime.Today,
                GioBatDau = sc?.GioBatDau ?? TimeSpan.Zero,
                GioKetThuc = sc?.GioKetThuc ?? TimeSpan.Zero,
                HangGhe = ghe?.HangGhe?.Trim() ?? "",
                SoGhe = ghe?.SoGhe ?? 0,
                LoaiGhe = ghe?.LoaiGhe ?? "Thuong",
                GiaVe = ct?.DonGia ?? 0
            };
        }
    }
}
