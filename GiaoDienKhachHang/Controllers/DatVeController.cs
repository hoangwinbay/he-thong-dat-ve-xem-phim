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

        // Bước 1: Chọn rạp
        public async Task<IActionResult> ChonRap(int? maPhim)
        {
            var raps = (await _gateway.GetRapsAsync())
                .Where(r => r.TrangThai)
                .OrderBy(r => r.TenRap)
                .ToList();

            if (maPhim.HasValue)
            {
                ViewBag.Phim = await _gateway.GetPhimByIdAsync(maPhim.Value);
            }

            ViewBag.SelectedPhim = maPhim;
            return View(raps);
        }

        // Bước 2: Chọn suất chiếu
        public async Task<IActionResult> ChonSuatChieu(int? maPhim, int? maRap, DateTime? ngayChieu)
        {
            var targetNgay = ngayChieu?.Date ?? DateTime.Today;

            var suatChieus = await _gateway.GetSuatChieusAsync(maPhim: maPhim, trangThai: "DangMoBan");
            if (maRap.HasValue)
            {
                suatChieus = suatChieus
                    .Where(s => s.PhongChieu != null && s.PhongChieu.MaRap == maRap.Value)
                    .ToList();
            }

            suatChieus = suatChieus
                .OrderBy(s => s.NgayChieu)
                .ThenBy(s => s.GioBatDau)
                .ToList();

            ViewBag.Phims = await _gateway.GetPhimsAsync("DangChieu");
            ViewBag.Raps = (await _gateway.GetRapsAsync()).Where(r => r.TrangThai).ToList();
            ViewBag.SelectedPhim = maPhim;
            ViewBag.SelectedRap = maRap;
            ViewBag.SelectedNgay = targetNgay;

            return View(suatChieus);
        }

        // Bước 3: Chọn ghế
        public async Task<IActionResult> ChonGhe(int id)
        {
            var suatChieu = await _gateway.GetSuatChieuByIdAsync(id, includeGhe: true);
            if (suatChieu == null) return NotFound();

            return View(suatChieu);
        }

        // Bước 4: Xác nhận thông tin đặt vé
        [HttpGet]
        public async Task<IActionResult> XacNhanDatVe(int id, string gheIds)
        {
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

            ViewBag.SuatChieu = suatChieu;
            ViewBag.SelectedGhes = ghes;
            ViewBag.TongTien = ghes.Sum(g => g.GiaVe);
            ViewBag.GheIds = string.Join(",", idList);

            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            if (maNguoiDung.HasValue)
            {
                ViewBag.CurrentUser = await _gateway.GetNguoiDungByIdAsync(maNguoiDung.Value);
            }

            return View();
        }

        // Bước 5: Thực hiện tạo đơn đặt vé qua Dịch vụ Đặt vé
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoDonDatVe(int maSuatChieu, string gheIds, string hoTen, string email, string? soDienThoai)
        {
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

            int maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung") ?? 0;
            if (maNguoiDung == 0)
            {
                var normalizedEmail = string.IsNullOrWhiteSpace(email)
                    ? $"khach_{DateTime.Now.Ticks}@cinebooking.vn"
                    : email.Trim();

                var users = await _gateway.GetNguoiDungsAsync();
                var existingUser = users.FirstOrDefault(u => u.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase));
                if (existingUser != null)
                {
                    maNguoiDung = existingUser.MaNguoiDung;
                }
                else
                {
                    var guestName = string.IsNullOrWhiteSpace(hoTen) ? "Khách hàng" : hoTen.Trim();
                    var reg = await _gateway.DangKyAsync(guestName, normalizedEmail, "123456", soDienThoai?.Trim());
                    if (!reg.Success || reg.Data == null)
                    {
                        TempData["Error"] = reg.ErrorMessage ?? "Không thể khởi tạo thông tin khách đặt vé.";
                        return RedirectToAction(nameof(ChonGhe), new { id = maSuatChieu });
                    }
                    maNguoiDung = reg.Data.MaNguoiDung;
                }
            }

            var booking = await _gateway.TaoDonDatVeAsync(maNguoiDung, maSuatChieu, idList);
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
