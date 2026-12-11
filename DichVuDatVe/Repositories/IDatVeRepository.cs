using DichVuDatVe.Models;

namespace DichVuDatVe.Repositories
{
    public interface IDatVeRepository
    {
        Task<DatVe?> GetByIdAsync(int id);
        Task<List<DatVe>> GetAllAsync(string? trangThai = null, int? maSuatChieu = null);
        Task<List<DatVe>> GetByNguoiDungAsync(int maNguoiDung);
        Task<List<GheSuatChieu>> GetGheSuatChieusAsync(List<int> ids);
        Task<DatVe> CreateAsync(DatVe datVe);
        Task UpdateAsync(DatVe datVe);
        Task DeleteAsync(DatVe datVe);
        Task UpdateGheSuatChieusAsync(List<GheSuatChieu> ghes);

        // Vé điện tử (gộp vào Dịch vụ Đặt vé)
        Task<List<VeDienTu>> GetAllVeAsync(string? trangThai = null);
        Task<VeDienTu?> GetVeByIdAsync(int maVe);
        Task<VeDienTu?> GetVeByMaQRAsync(string maQR);
        Task<List<VeDienTu>> GetVeByDatVeIdAsync(int maDatVe);
        Task CreateVeRangeAsync(List<VeDienTu> ves);
        Task UpdateVeAsync(VeDienTu ve);
    }
}
