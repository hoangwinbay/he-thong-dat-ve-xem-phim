using Microsoft.AspNetCore.Mvc;
using GiaoDienQuanTri.Services;

namespace GiaoDienQuanTri.Controllers
{
    public class TrangChuController : ControllerBaseMvc
    {
        private readonly SoaGatewayClient _gateway;

        public TrangChuController(SoaGatewayClient gateway)
        {
            _gateway = gateway;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _gateway.GetNguoiDungsAsync();
            var phims = await _gateway.GetPhimsAsync();
            var theLoais = await _gateway.GetTheLoaisAsync();

            ViewBag.TotalUsers = users.Count;
            ViewBag.TotalAdmins = users.Count(u => u.VaiTro == "QuanTri" || u.VaiTro == "QuanTriVien");
            ViewBag.TotalCustomers = users.Count(u => u.VaiTro == "KhachHang" || string.IsNullOrEmpty(u.VaiTro));

            ViewBag.TotalMovies = phims.Count;
            ViewBag.TotalShowingMovies = phims.Count(p => p.TrangThai == "DangChieu");
            ViewBag.TotalUpcomingMovies = phims.Count(p => p.TrangThai == "SapChieu");
            ViewBag.TotalGenres = theLoais.Count;

            ViewBag.RecentMovies = phims.OrderByDescending(p => p.MaPhim).Take(6).ToList();
            ViewBag.RecentUsers = users.OrderByDescending(u => u.MaNguoiDung).Take(6).ToList();

            return View();
        }
    }

    public abstract class ControllerBaseMvc : Controller
    {
    }
}
