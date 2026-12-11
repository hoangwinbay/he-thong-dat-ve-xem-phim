using System.Text.Json;
using CineGo.Grpc.Gateway;
using CongKetNoiAPI.Models;

namespace CongKetNoiAPI.Services
{
    public interface IGatewayAggregatorService
    {
        Task<AggregatedPhimSuatChieuDto> GetPhimWithSuatChieuAsync(int maPhim);
        Task<AggregatedSuatChieuGheDto> GetSuatChieuWithGheAsync(int maSuatChieu);
        Task<AggregatedDonDatVeDto> GetDonDatVeToanBoAsync(int maDatVe);
    }

    /// <summary>
    /// Hợp nhất dữ liệu song song từ nhiều dịch vụ đa ngôn ngữ (C#, Python, Node.js)
    /// thông qua kênh gRPC HTTP/2 Multiplexing.
    /// </summary>
    public class GatewayAggregatorService : IGatewayAggregatorService
    {
        private readonly IGrpcChannelPool _grpcPool;
        private readonly IGatewayService _gatewayService;
        private readonly ILogger<GatewayAggregatorService> _logger;

        public GatewayAggregatorService(
            IGrpcChannelPool grpcPool,
            IGatewayService gatewayService,
            ILogger<GatewayAggregatorService> logger)
        {
            _grpcPool = grpcPool;
            _gatewayService = gatewayService;
            _logger = logger;
        }

        public async Task<AggregatedPhimSuatChieuDto> GetPhimWithSuatChieuAsync(int maPhim)
        {
            var services = _gatewayService.GetRegisteredServices();
            var phimService = services.FirstOrDefault(s => s.Id == "DichVuQuanLyPhim");
            var suatChieuService = services.FirstOrDefault(s => s.Id == "DichVuQuanLySuatChieu");

            var phimTask = FetchViaGrpcAsync(phimService?.GrpcUrl, $"/api/QuanLyPhim/{maPhim}");
            var suatChieuTask = FetchViaGrpcAsync(suatChieuService?.GrpcUrl, "/api/QuanLySuatChieu", $"?maPhim={maPhim}");
            var danhGiaTask = FetchViaGrpcAsync(phimService?.GrpcUrl, $"/api/DanhGiaPhim/phim/{maPhim}/thong-ke");

            await Task.WhenAll(phimTask, suatChieuTask, danhGiaTask);

            return new AggregatedPhimSuatChieuDto
            {
                Phim = await phimTask,
                SuatChieus = await suatChieuTask,
                DanhGia = await danhGiaTask,
                GiaoThucTongHop = "gRPC HTTP/2 Multiplexing",
                ThoiGianTongHop = DateTime.Now
            };
        }

        public async Task<AggregatedSuatChieuGheDto> GetSuatChieuWithGheAsync(int maSuatChieu)
        {
            var services = _gatewayService.GetRegisteredServices();
            var suatChieuService = services.FirstOrDefault(s => s.Id == "DichVuQuanLySuatChieu");

            var suatChieuTask = FetchViaGrpcAsync(suatChieuService?.GrpcUrl, $"/api/QuanLySuatChieu/{maSuatChieu}");
            var gheTask = FetchViaGrpcAsync(suatChieuService?.GrpcUrl, $"/api/QuanLyGhe/suat-chieu/{maSuatChieu}");

            await Task.WhenAll(suatChieuTask, gheTask);

            return new AggregatedSuatChieuGheDto
            {
                SuatChieu = await suatChieuTask,
                SoDoGhe = await gheTask,
                GiaoThucTongHop = "gRPC HTTP/2 Multiplexing",
                ThoiGianTongHop = DateTime.Now
            };
        }

        public async Task<AggregatedDonDatVeDto> GetDonDatVeToanBoAsync(int maDatVe)
        {
            var services = _gatewayService.GetRegisteredServices();
            var datVeService = services.FirstOrDefault(s => s.Id == "DichVuDatVe");
            var thanhToanService = services.FirstOrDefault(s => s.Id == "DichVuThanhToan");

            var datVeTask = FetchViaGrpcAsync(datVeService?.GrpcUrl, $"/api/DatVe/{maDatVe}");
            var veTask = FetchViaGrpcAsync(datVeService?.GrpcUrl, $"/api/VeDienTu/datve/{maDatVe}");
            var thanhToanTask = FetchViaGrpcAsync(thanhToanService?.GrpcUrl, $"/api/ThanhToan/datve/{maDatVe}");

            await Task.WhenAll(datVeTask, veTask, thanhToanTask);

            return new AggregatedDonDatVeDto
            {
                DonDatVe = await datVeTask,
                VeDienTu = await veTask,
                ThanhToan = await thanhToanTask,
                GiaoThucTongHop = "gRPC HTTP/2 Multiplexing",
                ThoiGianTongHop = DateTime.Now
            };
        }

        private async Task<object?> FetchViaGrpcAsync(string? grpcUrl, string path, string queryString = "")
        {
            if (string.IsNullOrWhiteSpace(grpcUrl)) return null;
            try
            {
                var client = _grpcPool.GetClient(grpcUrl);
                var reply = await client.InvokeOperationAsync(new GrpcOperationRequest
                {
                    Method = "GET",
                    Path = path,
                    QueryString = queryString
                }, deadline: DateTime.UtcNow.AddSeconds(10));

                if (reply.StatusCode < 200 || reply.StatusCode >= 300 || string.IsNullOrWhiteSpace(reply.JsonBody))
                {
                    return null;
                }
                return JsonSerializer.Deserialize<object>(reply.JsonBody);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("gRPC Aggregator không thể lấy dữ liệu từ {GrpcUrl}{Path}: {Message}", grpcUrl, path, ex.Message);
                return null;
            }
        }
    }
}
