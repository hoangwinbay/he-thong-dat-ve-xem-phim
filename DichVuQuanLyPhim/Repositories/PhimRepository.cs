using Microsoft.EntityFrameworkCore;
using DichVuQuanLyPhim.Data;
using DichVuQuanLyPhim.Models;

namespace DichVuQuanLyPhim.Repositories
{
    public class PhimRepository : IPhimRepository
    {
        private readonly PhimDbContext _context;

        public PhimRepository(PhimDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Phim>> GetAllAsync(string? trangThai = null)
        {
            var query = _context.Phims
                .Include(p => p.PhimTheLoais)
                .ThenInclude(pt => pt.TheLoai)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                query = query.Where(p => p.TrangThai == trangThai);
            }

            return await query.ToListAsync();
        }

        public async Task<Phim?> GetByIdAsync(int id)
        {
            return await _context.Phims
                .Include(p => p.PhimTheLoais)
                .ThenInclude(pt => pt.TheLoai)
                .FirstOrDefaultAsync(p => p.MaPhim == id);
        }

        public async Task<Phim> AddAsync(Phim phim, List<int>? theLoaiIds)
        {
            await _context.Phims.AddAsync(phim);
            await _context.SaveChangesAsync();

            if (theLoaiIds != null && theLoaiIds.Any())
            {
                foreach (var tlId in theLoaiIds)
                {
                    _context.PhimTheLoais.Add(new PhimTheLoai { MaPhim = phim.MaPhim, MaTheLoai = tlId });
                }
                await _context.SaveChangesAsync();
            }

            return phim;
        }

        public async Task UpdateAsync(Phim phim, List<int>? theLoaiIds)
        {
            _context.Phims.Update(phim);

            if (theLoaiIds != null)
            {
                var existing = await _context.PhimTheLoais.Where(pt => pt.MaPhim == phim.MaPhim).ToListAsync();
                _context.PhimTheLoais.RemoveRange(existing);

                foreach (var tlId in theLoaiIds)
                {
                    _context.PhimTheLoais.Add(new PhimTheLoai { MaPhim = phim.MaPhim, MaTheLoai = tlId });
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var phim = await _context.Phims.FindAsync(id);
            if (phim != null)
            {
                var theLoais = await _context.PhimTheLoais.Where(pt => pt.MaPhim == id).ToListAsync();
                _context.PhimTheLoais.RemoveRange(theLoais);

                _context.Phims.Remove(phim);
                await _context.SaveChangesAsync();
            }
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<TheLoai>> GetAllTheLoaiAsync()
        {
            return await _context.TheLoais
                .Include(t => t.PhimTheLoais)
                .OrderBy(t => t.TenTheLoai)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<TheLoai?> GetTheLoaiByIdAsync(int id)
        {
            return await _context.TheLoais
                .Include(t => t.PhimTheLoais)
                .FirstOrDefaultAsync(t => t.MaTheLoai == id);
        }

        public async Task<bool> ExistsTheLoaiByNameAsync(string tenTheLoai, int? excludeId = null)
        {
            var normalized = tenTheLoai.Trim();
            return await _context.TheLoais.AnyAsync(t =>
                t.TenTheLoai == normalized && (!excludeId.HasValue || t.MaTheLoai != excludeId.Value));
        }

        public async Task<TheLoai> AddTheLoaiAsync(TheLoai theLoai)
        {
            await _context.TheLoais.AddAsync(theLoai);
            await _context.SaveChangesAsync();
            return theLoai;
        }

        public async Task UpdateTheLoaiAsync(TheLoai theLoai)
        {
            _context.TheLoais.Update(theLoai);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteTheLoaiAsync(int id)
        {
            var tl = await _context.TheLoais.FindAsync(id);
            if (tl != null)
            {
                var links = await _context.PhimTheLoais.Where(pt => pt.MaTheLoai == id).ToListAsync();
                _context.PhimTheLoais.RemoveRange(links);
                _context.TheLoais.Remove(tl);
                await _context.SaveChangesAsync();
            }
        }
    }
}

