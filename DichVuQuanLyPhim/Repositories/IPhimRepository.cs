using DichVuQuanLyPhim.Models;

namespace DichVuQuanLyPhim.Repositories
{
    public interface IPhimRepository
    {
        Task<IEnumerable<Phim>> GetAllAsync(string? trangThai = null);
        Task<Phim?> GetByIdAsync(int id);
        Task<Phim> AddAsync(Phim phim, List<int>? theLoaiIds);
        Task UpdateAsync(Phim phim, List<int>? theLoaiIds);
        Task DeleteAsync(int id);
        Task SaveChangesAsync();

        Task<IEnumerable<TheLoai>> GetAllTheLoaiAsync();
        Task<TheLoai?> GetTheLoaiByIdAsync(int id);
        Task<bool> ExistsTheLoaiByNameAsync(string tenTheLoai, int? excludeId = null);
        Task<TheLoai> AddTheLoaiAsync(TheLoai theLoai);
        Task UpdateTheLoaiAsync(TheLoai theLoai);
        Task DeleteTheLoaiAsync(int id);
    }
}

