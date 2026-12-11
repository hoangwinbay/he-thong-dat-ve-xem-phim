using Microsoft.AspNetCore.Mvc;
using GiaoDienKhachHang.Services;

namespace GiaoDienKhachHang.Controllers
{
    public class TrangChuController : Controller
    {
        private readonly SoaGatewayClient _gateway;

        public TrangChuController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> Index()
        {
            var dangChieu = (await _gateway.GetPhimsAsync("DangChieu")).Take(12).ToList();
            var sapChieu = (await _gateway.GetPhimsAsync("SapChieu")).Take(8).ToList();

            ViewBag.DangChieu = dangChieu;
            ViewBag.SapChieu = sapChieu;
            return View();
        }
    }
}
