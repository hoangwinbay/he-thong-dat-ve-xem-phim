using Microsoft.AspNetCore.Mvc;
using GiaoDienQuanTri.Models;
using GiaoDienQuanTri.Services;

namespace GiaoDienQuanTri.Controllers
{
    public class QuanLyDatVeController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public QuanLyDatVeController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        // GET: /QuanLyDatVe
        public async Task<IActionResult> Index(string? search, string? trangThai)
        {
            var allOrders = await _gateway.GetDatVesAsync();

            // Thống kê tổng quan toàn bộ đơn vé
            ViewBag.TongDon = allOrders.Count;
            ViewBag.DonDaThanhToan = allOrders.Count(d => d.TrangThai == "DaThanhToan");
            ViewBag.DonChoThanhToan = allOrders.Count(d => d.TrangThai == "ChoThanhToan");
            ViewBag.DonDaHuy = allOrders.Count(d => d.TrangThai == "DaHuy" || d.TrangThai == "HetHan");
            ViewBag.TongDoanhThu = allOrders
                .Where(d => d.TrangThai == "DaThanhToan")
                .Sum(d => d.TongTien);

            IEnumerable<DonDatVeAdmin> filtered = allOrders;

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                filtered = filtered.Where(d => d.TrangThai.Equals(trangThai, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var kw = search.Trim().TrimStart('#');
                filtered = filtered.Where(d =>
                    d.MaDatVe.ToString().Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    d.TenNguoiDung.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    d.EmailNguoiDung.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (d.SoDienThoai != null && d.SoDienThoai.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    d.TenPhim.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    d.TenPhong.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }

            ViewBag.Search = search;
            ViewBag.TrangThai = trangThai;

            return View(filtered.OrderByDescending(d => d.NgayDat).ToList());
        }

        // GET: /QuanLyDatVe/ChiTiet/1
        public async Task<IActionResult> ChiTiet(int id)
        {
            var datVe = await _gateway.GetDatVeByIdAsync(id);
            if (datVe == null)
            {
                TempData["ErrorMessage"] = $"Không tìm thấy đơn đặt vé #{id}.";
                return RedirectToAction(nameof(Index));
            }

            var thanhToan = await _gateway.GetThanhToanByDatVeIdAsync(id);
            var veDienTus = await _gateway.GetVeByDatVeIdAsync(id);

            ViewBag.ThanhToan = thanhToan;
            ViewBag.VeDienTus = veDienTus;

            return View(datVe);
        }

        // POST: /QuanLyDatVe/XacNhanThanhToan/6
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhanThanhToan(int id, string phuongThuc = "TienMatTaiRap")
        {
            var datVe = await _gateway.GetDatVeByIdAsync(id);
            if (datVe == null)
            {
                TempData["ErrorMessage"] = $"Không tìm thấy đơn đặt vé #{id}.";
                return RedirectToAction(nameof(Index));
            }

            var res = await _gateway.XacNhanThanhToanTaiQuayAsync(datVe, phuongThuc);
            if (res.Success)
            {
                TempData["SuccessMessage"] = $"Đã xác nhận thanh toán đơn #{id}, chốt ghế và phát hành vé điện tử QR thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = res.ErrorMessage ?? "Không thể xác nhận thanh toán.";
            }

            return RedirectToAction(nameof(ChiTiet), new { id });
        }

        // POST: /QuanLyDatVe/PhatHanhVe/1
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PhatHanhVe(int id)
        {
            var res = await _gateway.PhatHanhVeAsync(id);
            if (res.Success)
            {
                TempData["SuccessMessage"] = $"Đã phát hành vé điện tử QR cho đơn #{id} thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = res.ErrorMessage ?? "Không thể phát hành vé điện tử.";
            }
            return RedirectToAction(nameof(ChiTiet), new { id });
        }

        // POST: /QuanLyDatVe/HuyDon/6
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyDon(int id)
        {
            var res = await _gateway.HuyDonDatVeAsync(id);
            if (res.Success)
            {
                TempData["SuccessMessage"] = $"Đã hủy đơn đặt vé #{id} và giải phóng ghế thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = res.ErrorMessage ?? "Không thể hủy đơn đặt vé.";
            }
            return RedirectToAction(nameof(ChiTiet), new { id });
        }

        // POST: /QuanLyDatVe/Xoa/6
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Xoa(int id)
        {
            var res = await _gateway.XoaDonDatVeAsync(id);
            if (res.Success)
            {
                TempData["SuccessMessage"] = $"Đã xóa đơn đặt vé #{id} khỏi hệ thống.";
            }
            else
            {
                TempData["ErrorMessage"] = res.ErrorMessage ?? "Không thể xóa đơn đặt vé (có thể đơn đã gắn với giao dịch thanh toán).";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /QuanLyDatVe/SoatVe
        [HttpGet]
        public IActionResult SoatVe(string? maQR)
        {
            ViewBag.MaQR = maQR;
            return View();
        }

        // POST: /QuanLyDatVe/SoatVe
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoatVe(string maQR, bool _ = true)
        {
            if (string.IsNullOrWhiteSpace(maQR))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập hoặc quét mã QR trên thẻ vé điện tử.";
                return View();
            }

            var ketQua = await _gateway.SoatVeQRAsync(maQR);
            ViewBag.MaQR = maQR.Trim();
            ViewBag.KetQua = ketQua;
            return View();
        }
    }
}
