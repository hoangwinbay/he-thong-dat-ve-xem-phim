using GiaoDienKhachHang.Models;
using GiaoDienKhachHang.Services;
using Microsoft.AspNetCore.Mvc;

namespace GiaoDienKhachHang.Controllers
{
    public class PhimController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public PhimController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> DanhSach(string? trangThai, int? theLoaiId, string? search)
        {
            var allPhims = await _gateway.GetPhimsAsync(trangThai);
            IEnumerable<Phim> query = allPhims;

            if (theLoaiId.HasValue)
            {
                query = query.Where(p => p.PhimTheLoais.Any(pt => pt.MaTheLoai == theLoaiId.Value));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.TenPhim.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (p.DienVien != null && p.DienVien.Contains(search, StringComparison.OrdinalIgnoreCase)));
            }

            ViewBag.TheLoais = await _gateway.GetTheLoaisAsync();
            ViewBag.SelectedTrangThai = trangThai;
            ViewBag.SelectedTheLoai = theLoaiId;
            ViewBag.Search = search;

            var list = query.OrderByDescending(p => p.MaPhim).ToList();
            return View(list);
        }

        public async Task<IActionResult> ChiTiet(int id)
        {
            var phim = await _gateway.GetPhimByIdAsync(id);
            if (phim == null) return NotFound();

            var suatChieus = (await _gateway.GetSuatChieusAsync(maPhim: id, trangThai: "DangMoBan"))
                .OrderBy(s => s.NgayChieu)
                .ThenBy(s => s.GioBatDau)
                .ToList();

            ViewBag.SuatChieus = suatChieus;

            var danhGias = (await _gateway.GetDanhGiaByPhimAsync(id))
                .OrderByDescending(d => d.NgayDanhGia)
                .ToList();

            ViewBag.DanhGias = danhGias;
            ViewBag.TongSoDanhGia = danhGias.Count;
            ViewBag.DiemTrungBinh = danhGias.Count > 0 ? Math.Round(danhGias.Average(d => d.SoSao), 1) : 0;

            return View(phim);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuiDanhGia(int maPhim, int soSao, string? binhLuan, string? email)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue && !string.IsNullOrWhiteSpace(email))
            {
                var users = await _gateway.GetNguoiDungsAsync();
                var user = users.FirstOrDefault(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));
                if (user != null)
                {
                    maNguoiDung = user.MaNguoiDung;
                }
            }

            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập hoặc nhập đúng email tài khoản đã đăng ký để gửi đánh giá phim.";
                return RedirectToAction(nameof(ChiTiet), new { id = maPhim });
            }

            if (soSao < 1 || soSao > 5)
            {
                TempData["Error"] = "Số sao đánh giá phải từ 1 đến 5 sao.";
                return RedirectToAction(nameof(ChiTiet), new { id = maPhim });
            }

            var result = await _gateway.GuiDanhGiaAsync(maNguoiDung.Value, maPhim, soSao, binhLuan);
            if (!result.Success)
            {
                TempData["Error"] = result.ErrorMessage ?? "Không thể gửi đánh giá.";
            }
            else
            {
                TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá cho phim!";
            }

            return RedirectToAction(nameof(ChiTiet), new { id = maPhim });
        }
    }
}
