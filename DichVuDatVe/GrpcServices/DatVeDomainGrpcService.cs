using CineGo.Grpc.DatVe;
using DichVuDatVe.Services;
using Grpc.Core;

namespace DichVuDatVe.GrpcServices
{
    /// <summary>
    /// Hợp đồng gRPC Liên dịch vụ (East-West):
    /// Phục vụ các lời gọi gRPC trực tiếp từ CongKetNoiAPI (kiểm tra ownership) và DichVuThanhToan (Node.js :6087)
    /// sang DichVuDatVe (C# :6086).
    /// </summary>
    public class DatVeDomainGrpcService : DatVeGrpc.DatVeGrpcBase
    {
        private readonly IDatVeService _datVeService;
        private readonly ILogger<DatVeDomainGrpcService> _logger;

        public DatVeDomainGrpcService(IDatVeService datVeService, ILogger<DatVeDomainGrpcService> logger)
        {
            _datVeService = datVeService;
            _logger = logger;
        }

        public override async Task<ThongTinDonThanhToanReply> LayDonChoThanhToan(DonDatVeIdRequest request, ServerCallContext context)
        {
            _logger.LogInformation("[CorrelationId={CorrelationId}] [DatVeGrpc] LayDonChoThanhToan #{MaDatVe}",
                request.CorrelationId ?? "-", request.MaDatVe);

            var don = await _datVeService.GetByIdAsync(request.MaDatVe);
            if (don == null)
            {
                return new ThongTinDonThanhToanReply
                {
                    TonTai = false,
                    ThongBao = $"Không tìm thấy đơn đặt vé #{request.MaDatVe}"
                };
            }

            return new ThongTinDonThanhToanReply
            {
                TonTai = true,
                MaDatVe = don.MaDatVe,
                MaNguoiDung = don.MaNguoiDung,
                MaSuatChieu = don.MaSuatChieu,
                TongTien = (double)don.TongTien,
                TrangThai = don.TrangThai ?? "",
                TenPhim = don.TenPhim ?? "",
                ThongBao = "OK"
            };
        }

        public override async Task<XacNhanThanhToanReply> XacNhanThanhToanVaPhatHanhVe(XacNhanThanhToanRequest request, ServerCallContext context)
        {
            var cid = string.IsNullOrWhiteSpace(request.CorrelationId) ? "-" : request.CorrelationId;
            try
            {
                _logger.LogInformation(
                    "[CorrelationId={CorrelationId}] [gRPC East-West] XacNhanThanhToanVaPhatHanhVe cho đơn #{MaDatVe} (GD: {MaGD}, IdemKey: {IdemKey})",
                    cid, request.MaDatVe, request.MaGiaoDich, request.IdempotencyKey ?? "-");

                var updated = await _datVeService.CapNhatTrangThaiAsync(request.MaDatVe, "DaThanhToan", cid);
                if (!updated)
                {
                    return new XacNhanThanhToanReply
                    {
                        ThanhCong = false,
                        ThongBao = $"Không tìm thấy đơn đặt vé #{request.MaDatVe} để xác nhận thanh toán."
                    };
                }

                var tickets = await _datVeService.PhatHanhVeChoDonDatVeAsync(request.MaDatVe, cid);
                var reply = new XacNhanThanhToanReply
                {
                    ThanhCong = true,
                    SoVePhatHanh = tickets.Count,
                    ThongBao = $"Đã chốt đơn #{request.MaDatVe} sang DaThanhToan, khóa ghế DaDat qua Python gRPC và phát hành {tickets.Count} vé QR."
                };
                reply.DanhSachMaQr.AddRange(tickets.Select(t => t.MaQR));
                return reply;
            }
            catch (BusinessRuleException ex)
            {
                _logger.LogWarning("[CorrelationId={CorrelationId}] [DatVeGrpc] Từ chối nghiệp vụ: {Message}", cid, ex.Message);
                return new XacNhanThanhToanReply
                {
                    ThanhCong = false,
                    ThongBao = ex.Message
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[CorrelationId={CorrelationId}] [gRPC East-West] Lỗi XacNhanThanhToanVaPhatHanhVe cho đơn #{MaDatVe}", cid, request.MaDatVe);
                return new XacNhanThanhToanReply
                {
                    ThanhCong = false,
                    ThongBao = ex.Message
                };
            }
        }

        public override async Task<HoanTienDonReply> HuyDonKhiHoanTien(HoanTienDonRequest request, ServerCallContext context)
        {
            var cid = string.IsNullOrWhiteSpace(request.CorrelationId) ? "-" : request.CorrelationId;
            try
            {
                _logger.LogInformation("[CorrelationId={CorrelationId}] [gRPC East-West] HuyDonKhiHoanTien cho đơn #{MaDatVe} ({LyDo})",
                    cid, request.MaDatVe, request.LyDo);

                var ok = await _datVeService.HuyDonDatVeAsync(request.MaDatVe, cid);
                return new HoanTienDonReply
                {
                    ThanhCong = ok,
                    ThongBao = ok
                        ? $"Đã hủy đơn #{request.MaDatVe}, hủy vé QR và giải phóng ghế qua Python SuatChieuGrpc."
                        : $"Không tìm thấy đơn đặt vé #{request.MaDatVe}."
                };
            }
            catch (BusinessRuleException ex)
            {
                return new HoanTienDonReply
                {
                    ThanhCong = false,
                    ThongBao = ex.Message
                };
            }
            catch (Exception ex)
            {
                return new HoanTienDonReply
                {
                    ThanhCong = false,
                    ThongBao = ex.Message
                };
            }
        }
    }
}
