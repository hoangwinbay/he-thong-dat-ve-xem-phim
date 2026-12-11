using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class DatVeController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public DatVeController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        // Trang giới thiệu thông tin Rạp CineGo & Danh sách 5 phòng chiếu (cho phép khách xem)
        public async Task<IActionResult> ChonRap(int? maPhim)
        {
            var phongs = (await _gateway.GetPhongChieusAsync())
                .Where(p => p.TrangThai)
                .OrderBy(p => p.MaPhong)
                .ToList();

            if (maPhim.HasValue)
            {
                ViewBag.Phim = await _gateway.GetPhimByIdAsync(maPhim.Value);
            }

            ViewBag.SelectedPhim = maPhim;
            return View(phongs);
        }

        // Bước 1: Xem lịch chiếu & Chọn suất chiếu (cho phép khách xem lịch)
        public async Task<IActionResult> ChonSuatChieu(int? maPhim, int? maPhong, DateTime? ngayChieu)
        {
            var targetNgay = ngayChieu?.Date ?? DateTime.Today;

            var suatChieus = await _gateway.GetSuatChieusAsync(
                maPhim: maPhim,
                maPhong: maPhong,
                ngayChieu: targetNgay,
                trangThai: "DangMoBan");

            if (!suatChieus.Any() && !ngayChieu.HasValue)
            {
                suatChieus = await _gateway.GetSuatChieusAsync(maPhim: maPhim, maPhong: maPhong, trangThai: "DangMoBan");
            }

            suatChieus = suatChieus
                .OrderBy(s => s.NgayChieu)
                .ThenBy(s => s.GioBatDau)
                .ToList();

            ViewBag.Phims = await _gateway.GetPhimsAsync("DangChieu");
            ViewBag.PhongChieus = (await _gateway.GetPhongChieusAsync()).Where(p => p.TrangThai).ToList();
            ViewBag.SelectedPhim = maPhim;
            ViewBag.SelectedPhong = maPhong;
            ViewBag.SelectedNgay = targetNgay;

            return View(suatChieus);
        }

        // Bước 2: Chọn ghế ngồi (BẮT BUỘC ĐĂNG NHẬP)
        public async Task<IActionResult> ChonGhe(int id)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để chọn ghế và đặt vé xem phim!";
                var returnUrl = Url.Action(nameof(ChonGhe), "DatVe", new { id });
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl });
            }

            var suatChieu = await _gateway.GetSuatChieuByIdAsync(id, includeGhe: true);
            if (suatChieu == null) return NotFound();

            return View(suatChieu);
        }

        // Bước 3: Xác nhận thông tin đặt vé (BẮT BUỘC ĐĂNG NHẬP)
        [HttpGet]
        public async Task<IActionResult> XacNhanDatVe(int id, string gheIds)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để tiếp tục đặt vé!";
                var returnUrl = Url.Action(nameof(XacNhanDatVe), "DatVe", new { id, gheIds });
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl });
            }

            var suatChieu = await _gateway.GetSuatChieuByIdAsync(id, includeGhe: false);
            if (suatChieu == null) return NotFound();

            var idList = (gheIds ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var parsed) ? parsed : 0)
                .Where(i => i > 0)
                .ToList();

            if (!idList.Any())
            {
                TempData["Error"] = "Vui lòng chọn ít nhất một ghế để tiếp tục đặt vé!";
                return RedirectToAction(nameof(ChonGhe), new { id });
            }

            var allGhes = await _gateway.GetGheSuatChieuBySuatAsync(id);
            var ghes = allGhes.Where(g => idList.Contains(g.MaGheSuatChieu)).ToList();

            var currentUser = await _gateway.GetNguoiDungByIdAsync(maNguoiDung.Value);
            if (currentUser == null)
            {
                HttpContext.Session.Clear();
                TempData["Error"] = "Không tìm thấy thông tin tài khoản. Vui lòng đăng nhập lại!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            ViewBag.SuatChieu = suatChieu;
            ViewBag.SelectedGhes = ghes;
            ViewBag.TongTien = ghes.Sum(g => g.GiaVe);
            ViewBag.GheIds = string.Join(",", idList);
            ViewBag.CurrentUser = currentUser;

            return View();
        }

        // Bước 4: Thực hiện tạo đơn đặt vé (BẮT BUỘC ĐĂNG NHẬP - Không cho phép khách vãng lai đặt vé)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoDonDatVe(int maSuatChieu, string gheIds)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (!maNguoiDung.HasValue)
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản trước khi xác nhận đặt vé!";
                var returnUrl = Url.Action(nameof(ChonGhe), "DatVe", new { id = maSuatChieu });
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl });
            }

            var idList = (gheIds ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var parsed) ? parsed : 0)
                .Where(i => i > 0)
                .ToList();

            if (!idList.Any())
            {
                TempData["Error"] = "Chưa có ghế nào được chọn!";
                return RedirectToAction(nameof(ChonGhe), new { id = maSuatChieu });
            }

            var booking = await _gateway.TaoDonDatVeAsync(maNguoiDung.Value, maSuatChieu, idList);
            if (!booking.Success || booking.Data == null)
            {
                TempData["Error"] = booking.ErrorMessage ?? "Không thể tạo đơn đặt vé. Vui lòng thử lại.";
                return RedirectToAction(nameof(ChonGhe), new { id = maSuatChieu });
            }

            TempData["Success"] = $"🎉 Đặt vé thành công! Mã đơn đặt vé: #{booking.Data.MaDatVe}. Vui lòng thanh toán trong vòng 10 phút.";
            return RedirectToAction("Index", "ThanhToan", new { maDatVe = booking.Data.MaDatVe });
        }
    }
}
