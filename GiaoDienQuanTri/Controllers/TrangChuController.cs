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
            var usersTask = _gateway.GetNguoiDungsAsync();
            var phimsTask = _gateway.GetPhimsAsync();
            var theLoaisTask = _gateway.GetTheLoaisAsync();
            var datVesTask = _gateway.GetDatVesAsync();

            await Task.WhenAll(usersTask, phimsTask, theLoaisTask, datVesTask);

            var users = await usersTask;
            var phims = await phimsTask;
            var theLoais = await theLoaisTask;
            var datVes = await datVesTask;

            ViewBag.TotalUsers = users.Count;
            ViewBag.TotalAdmins = users.Count(u => u.VaiTro == "QuanTri" || u.VaiTro == "QuanTriVien");
            ViewBag.TotalCustomers = users.Count(u => u.VaiTro == "KhachHang" || string.IsNullOrEmpty(u.VaiTro));

            ViewBag.TotalMovies = phims.Count;
            ViewBag.TotalShowingMovies = phims.Count(p => p.TrangThai == "DangChieu");
            ViewBag.TotalUpcomingMovies = phims.Count(p => p.TrangThai == "SapChieu");
            ViewBag.TotalGenres = theLoais.Count;

            ViewBag.TotalBookings = datVes.Count;
            ViewBag.PaidBookings = datVes.Count(d => d.TrangThai == "DaThanhToan");
            ViewBag.PendingBookings = datVes.Count(d => d.TrangThai == "ChoThanhToan");
            ViewBag.TotalRevenue = datVes.Where(d => d.TrangThai == "DaThanhToan").Sum(d => d.TongTien);

            ViewBag.RecentBookings = datVes.OrderByDescending(d => d.NgayDat).Take(6).ToList();
            ViewBag.RecentMovies = phims.OrderByDescending(p => p.MaPhim).Take(6).ToList();
            ViewBag.RecentUsers = users.OrderByDescending(u => u.MaNguoiDung).Take(6).ToList();

            return View();
        }
    }

    public abstract class ControllerBaseMvc : Controller
    {
    }
}
