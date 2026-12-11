using DichVuDatVe.DTOs;

namespace DichVuDatVe.Services
{
    public interface IDatVeService
    {
        Task<DonDatVeDTO> TaoDonDatVeAsync(TaoDonDatVeDTO dto, string? correlationId = null);
        Task<DonDatVeDTO?> GetByIdAsync(int id);
        Task<List<DonDatVeDTO>> GetAllAsync(string? trangThai = null, int? maSuatChieu = null);
        Task<List<DonDatVeDTO>> GetByNguoiDungAsync(int maNguoiDung);
        Task<bool> CapNhatTrangThaiAsync(int id, string trangThai, string? correlationId = null);
        Task<bool> HuyDonDatVeAsync(int id, string? correlationId = null);
        Task<bool> GiaHanGiuGheAsync(int id, string? correlationId = null);
        Task<bool> DeleteAsync(int id, string? correlationId = null);

        // Vé điện tử
        Task<List<VeDienTuDTO>> PhatHanhVeChoDonDatVeAsync(int maDatVe, string? correlationId = null);
        Task<KetQuaSoatVeDTO> KiemTraVaSoatVeAsync(string maQR);
        Task<VeDienTuDTO?> GetVeByIdAsync(int id);
        Task<VeDienTuDTO?> GetVeByMaQRAsync(string maQR);
        Task<List<VeDienTuDTO>> GetVeByDatVeIdAsync(int maDatVe);
        Task<List<VeDienTuDTO>> GetAllVeAsync(string? trangThai = null);
        Task<bool> HuyVeAsync(int id);
    }
}
