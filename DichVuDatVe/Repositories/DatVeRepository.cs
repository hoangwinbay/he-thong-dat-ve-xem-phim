using Microsoft.EntityFrameworkCore;
using DichVuDatVe.Data;
using DichVuDatVe.Models;

namespace DichVuDatVe.Repositories
{
    public class DatVeRepository : IDatVeRepository
    {
        private readonly DatVeDbContext _context;

        public DatVeRepository(DatVeDbContext context)
        {
            _context = context;
        }

        private IQueryable<DatVe> BaseDatVeQuery() =>
            _context.DatVes
                .Include(dv => dv.NguoiDung)
                .Include(dv => dv.SuatChieu)
                    .ThenInclude(sc => sc!.Phim)
                .Include(dv => dv.SuatChieu)
                    .ThenInclude(sc => sc!.PhongChieu)
                .Include(dv => dv.ChiTietDatVes)
                    .ThenInclude(ct => ct.GheSuatChieu)
                        .ThenInclude(gsc => gsc!.GheNgoi);

        private IQueryable<VeDienTu> BaseVeQuery() =>
            _context.VeDienTus
                .Include(v => v.ChiTietDatVe)
                    .ThenInclude(ct => ct!.DatVe)
                        .ThenInclude(dv => dv!.NguoiDung)
                .Include(v => v.ChiTietDatVe)
                    .ThenInclude(ct => ct!.DatVe)
                        .ThenInclude(dv => dv!.SuatChieu)
                            .ThenInclude(sc => sc!.Phim)
                .Include(v => v.ChiTietDatVe)
                    .ThenInclude(ct => ct!.DatVe)
                        .ThenInclude(dv => dv!.SuatChieu)
                            .ThenInclude(sc => sc!.PhongChieu)
                .Include(v => v.ChiTietDatVe)
                    .ThenInclude(ct => ct!.GheSuatChieu)
                        .ThenInclude(gsc => gsc!.GheNgoi);

        public async Task<DatVe?> GetByIdAsync(int id)
        {
            return await BaseDatVeQuery().FirstOrDefaultAsync(dv => dv.MaDatVe == id);
        }

        public async Task<List<DatVe>> GetAllAsync(string? trangThai = null, int? maSuatChieu = null)
        {
            var query = BaseDatVeQuery();

            if (!string.IsNullOrWhiteSpace(trangThai))
                query = query.Where(dv => dv.TrangThai == trangThai);

            if (maSuatChieu.HasValue)
                query = query.Where(dv => dv.MaSuatChieu == maSuatChieu.Value);

            return await query.OrderByDescending(dv => dv.NgayDat).ToListAsync();
        }

        public async Task<List<DatVe>> GetByNguoiDungAsync(int maNguoiDung)
        {
            return await BaseDatVeQuery()
                .Where(dv => dv.MaNguoiDung == maNguoiDung)
                .OrderByDescending(dv => dv.NgayDat)
                .ToListAsync();
        }

        public async Task<List<GheSuatChieu>> GetGheSuatChieusAsync(List<int> ids)
        {
            return await _context.GheSuatChieus
                .Include(g => g.GheNgoi)
                .Where(g => ids.Contains(g.MaGheSuatChieu))
                .ToListAsync();
        }

        public async Task<DatVe> CreateAsync(DatVe datVe)
        {
            _context.DatVes.Add(datVe);
            await _context.SaveChangesAsync();
            return datVe;
        }

        public async Task UpdateAsync(DatVe datVe)
        {
            _context.DatVes.Update(datVe);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(DatVe datVe)
        {
            _context.DatVes.Remove(datVe);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateGheSuatChieusAsync(List<GheSuatChieu> ghes)
        {
            _context.GheSuatChieus.UpdateRange(ghes);
            await _context.SaveChangesAsync();
        }

        // ================= VÉ ĐIỆN TỬ =================
        public async Task<List<VeDienTu>> GetAllVeAsync(string? trangThai = null)
        {
            var query = BaseVeQuery();
            if (!string.IsNullOrWhiteSpace(trangThai))
                query = query.Where(v => v.TrangThai == trangThai);
            return await query.OrderByDescending(v => v.NgayPhatHanh).ToListAsync();
        }

        public async Task<VeDienTu?> GetVeByIdAsync(int maVe)
        {
            return await BaseVeQuery().FirstOrDefaultAsync(v => v.MaVe == maVe);
        }

        public async Task<VeDienTu?> GetVeByMaQRAsync(string maQR)
        {
            return await BaseVeQuery().FirstOrDefaultAsync(v => v.MaQR == maQR);
        }

        public async Task<List<VeDienTu>> GetVeByDatVeIdAsync(int maDatVe)
        {
            return await BaseVeQuery()
                .Where(v => v.ChiTietDatVe != null && v.ChiTietDatVe.MaDatVe == maDatVe)
                .OrderBy(v => v.MaVe)
                .ToListAsync();
        }

        public async Task CreateVeRangeAsync(List<VeDienTu> ves)
        {
            _context.VeDienTus.AddRange(ves);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateVeAsync(VeDienTu ve)
        {
            _context.VeDienTus.Update(ve);
            await _context.SaveChangesAsync();
        }
    }
}
