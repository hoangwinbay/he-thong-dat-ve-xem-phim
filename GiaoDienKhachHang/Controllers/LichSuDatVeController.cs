using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Models;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class LichSuDatVeController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public LichSuDatVeController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> Index(string? emailTraCuu)
        {
            var maNguoiDung = HttpContext.Session.GetInt32("MaNguoiDung");
            List<DatVe> donDatVes;

            if (maNguoiDung.HasValue)
            {
                donDatVes = await _gateway.GetDatVesByNguoiDungAsync(maNguoiDung.Value);
            }
            else if (!string.IsNullOrWhiteSpace(emailTraCuu))
            {
                var all = await _gateway.GetDatVesAsync();
                donDatVes = all
                    .Where(dv => dv.NguoiDung != null && dv.NguoiDung.Email.Equals(emailTraCuu.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
                ViewBag.EmailTraCuu = emailTraCuu;
            }
            else
            {
                donDatVes = (await _gateway.GetDatVesAsync()).Take(10).ToList();
            }

            return View(donDatVes.OrderByDescending(dv => dv.NgayDat).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyDon(int id)
        {
            var datVe = await _gateway.GetDatVeByIdAsync(id);
            if (datVe == null)
            {
                TempData["Error"] = "Không tìm thấy đơn đặt vé cần hủy.";
                return RedirectToAction(nameof(Index));
            }

            if (datVe.TrangThai != "ChoThanhToan")
            {
                TempData["Error"] = "Chỉ có thể hủy đơn đặt vé đang ở trạng thái 'Chờ thanh toán'.";
                return RedirectToAction(nameof(Index));
            }

            var res = await _gateway.HuyDonDatVeAsync(id);
            if (!res.Success)
            {
                TempData["Error"] = res.ErrorMessage ?? "Không thể hủy đơn đặt vé.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"Đã hủy thành công đơn đặt vé #{id} và giải phóng ghế.";
            return RedirectToAction(nameof(Index));
        }
    }
}
