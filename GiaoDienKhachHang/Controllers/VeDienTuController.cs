using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class VeDienTuController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public VeDienTuController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        // GET: /VeDienTu/DonDatVe?maDatVe=1
        public async Task<IActionResult> DonDatVe(int maDatVe)
        {
            var datVe = await _gateway.GetDatVeByIdAsync(maDatVe);
            if (datVe == null)
            {
                TempData["Error"] = "Không tìm thấy thông tin đơn đặt vé.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            var tickets = await _gateway.GetVeByDatVeIdAsync(maDatVe);
            if (tickets.Count < datVe.ChiTietDatVes.Count)
            {
                await _gateway.PhatHanhVeAsync(maDatVe);
                tickets = await _gateway.GetVeByDatVeIdAsync(maDatVe);
            }

            var ticketByChiTiet = tickets.ToDictionary(v => v.MaChiTiet, v => v);
            foreach (var ct in datVe.ChiTietDatVes)
            {
                if (ticketByChiTiet.TryGetValue(ct.MaChiTiet, out var ve))
                {
                    ct.VeDienTu = ve;
                }
            }

            return View(datVe);
        }

        // GET: /VeDienTu/ChiTiet/5
        public async Task<IActionResult> ChiTiet(int id)
        {
            var ve = await _gateway.GetVeByIdAsync(id);
            if (ve == null)
            {
                TempData["Error"] = "Không tìm thấy vé điện tử.";
                return RedirectToAction("Index", "LichSuDatVe");
            }

            return View(ve);
        }
    }
}
