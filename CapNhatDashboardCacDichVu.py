import os

services = [
    {
        "folder": "DichVuQuanLyPhim",
        "name": "Dịch Vụ Quản Lý Phim",
        "port": 5081,
        "icon": "bi-film",
        "color": "danger",
        "table": "dbo.Phim, dbo.TheLoai",
        "desc": "Microservice độc lập chịu trách nhiệm quản lý danh mục phim, thể loại, thông tin đạo diễn, diễn viên, thời lượng, poster và trailer.",
        "endpoints": [
            ("GET", "/api/QuanLyPhim", "Lấy toàn bộ danh sách phim", "/api/QuanLyPhim"),
            ("GET", "/api/QuanLyPhim/1", "Xem chi tiết phim ID = 1", "/api/QuanLyPhim/1"),
            ("GET", "/api/QuanLyPhim/dang-chieu", "Danh sách các phim đang chiếu rạp", "/api/QuanLyPhim/dang-chieu"),
            ("GET", "/api/QuanLyPhim/sap-chieu", "Danh sách các phim sắp chiếu rạp", "/api/QuanLyPhim/sap-chieu"),
            ("GET", "/api/QuanLyPhim/the-loai", "Danh mục tất cả thể loại phim", "/api/QuanLyPhim/the-loai")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuQuanLyPhim.Data;", "using DichVuQuanLyPhim.Repositories;", "using DichVuQuanLyPhim.Services;"],
        "context": "PhimDbContext",
        "repo": "IPhimRepository, PhimRepository",
        "service": "IPhimService, PhimService"
    },
    {
        "folder": "DichVuQuanLyRap",
        "name": "Dịch Vụ Quản Lý Rạp Chiếu Phim",
        "port": 5084,
        "icon": "bi-building",
        "color": "success",
        "table": "dbo.RapChieu, dbo.PhongChieu",
        "desc": "Microservice độc lập chịu trách nhiệm quản lý hệ thống cụm rạp chiếu, địa chỉ chi nhánh, danh sách phòng chiếu trực thuộc.",
        "endpoints": [
            ("GET", "/api/QuanLyRap", "Lấy danh sách tất cả cụm rạp", "/api/QuanLyRap"),
            ("GET", "/api/QuanLyRap/1", "Xem chi tiết cụm rạp ID = 1", "/api/QuanLyRap/1"),
            ("GET", "/api/QuanLyRap/1/phong-chieu", "Danh sách phòng chiếu thuộc cụm rạp 1", "/api/QuanLyRap/1/phong-chieu")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuQuanLyRap.Data;", "using DichVuQuanLyRap.Repositories;", "using DichVuQuanLyRap.Services;"],
        "context": "RapDbContext",
        "repo": "IRapRepository, RapRepository",
        "service": "IRapService, RapService"
    },
    {
        "folder": "DichVuQuanLySuatChieu",
        "name": "Dịch Vụ Quản Lý Suất Chiếu",
        "port": 5053,
        "icon": "bi-clock-history",
        "color": "warning",
        "table": "dbo.SuatChieu",
        "desc": "Microservice độc lập chịu trách nhiệm lập lịch chiếu phim theo phòng, ngày chiếu, khung giờ bắt đầu/kết thúc và giá vé cơ sở.",
        "endpoints": [
            ("GET", "/api/QuanLySuatChieu", "Lấy danh sách tất cả suất chiếu", "/api/QuanLySuatChieu"),
            ("GET", "/api/QuanLySuatChieu/1", "Chi tiết suất chiếu ID = 1", "/api/QuanLySuatChieu/1"),
            ("GET", "/api/QuanLySuatChieu?maPhim=1", "Lọc suất chiếu theo phim ID = 1", "/api/QuanLySuatChieu?maPhim=1")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuQuanLySuatChieu.Data;", "using DichVuQuanLySuatChieu.Repositories;", "using DichVuQuanLySuatChieu.Services;"],
        "context": "SuatChieuDbContext",
        "repo": "ISuatChieuRepository, SuatChieuRepository",
        "service": "ISuatChieuService, SuatChieuService"
    },
    {
        "folder": "DichVuQuanLyGhe",
        "name": "Dịch Vụ Quản Lý Ghế Ngồi",
        "port": 5241,
        "icon": "bi-grid-3x3-gap-fill",
        "color": "info",
        "table": "dbo.GheNgoi, dbo.GheSuatChieu",
        "desc": "Microservice độc lập chịu trách nhiệm quản lý sơ đồ ghế phòng chiếu (Thường, VIP), trạng thái ghế trống, giữ chỗ hoặc đã đặt.",
        "endpoints": [
            ("GET", "/api/QuanLyGhe/phong/1", "Sơ đồ bố cục tất cả ghế của Phòng 1", "/api/QuanLyGhe/phong/1"),
            ("GET", "/api/QuanLyGhe/suat-chieu/1", "Trạng thái ghế theo Suất chiếu ID = 1", "/api/QuanLyGhe/suat-chieu/1")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuQuanLyGhe.Data;", "using DichVuQuanLyGhe.Repositories;", "using DichVuQuanLyGhe.Services;"],
        "context": "GheDbContext",
        "repo": "IGheRepository, GheRepository",
        "service": "IGheService, GheService"
    },
    {
        "folder": "DichVuDatVe",
        "name": "Dịch Vụ Đặt Vé (Booking Service)",
        "port": 5086,
        "icon": "bi-cart-check-fill",
        "color": "primary",
        "table": "dbo.DatVe, dbo.ChiTietDatVe",
        "desc": "Trung tâm điều phối giao dịch: tiếp nhận yêu cầu đặt vé, kiểm tra ghế, điều phối giữ chỗ, tính tổng tiền và tạo đơn hàng.",
        "endpoints": [
            ("GET", "/api/DatVe", "Lấy danh sách tất cả đơn đặt vé", "/api/DatVe"),
            ("GET", "/api/DatVe/1", "Chi tiết đơn đặt vé ID = 1", "/api/DatVe/1"),
            ("GET", "/api/DatVe/nguoidung/1", "Lịch sử đặt vé của Người dùng ID = 1", "/api/DatVe/nguoidung/1")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuDatVe.Data;", "using DichVuDatVe.Repositories;", "using DichVuDatVe.Services;"],
        "context": "DatVeDbContext",
        "repo": "IDatVeRepository, DatVeRepository",
        "service": "IDatVeService, DatVeService"
    },
    {
        "folder": "DichVuThanhToan",
        "name": "Dịch Vụ Thanh Toán (Payment Service)",
        "port": 5087,
        "icon": "bi-credit-card-2-front-fill",
        "color": "success",
        "table": "dbo.ThanhToan",
        "desc": "Microservice độc lập xử lý giao dịch qua cổng VNPay, MoMo, Thẻ quốc tế, kiểm tra kết quả và cập nhật trạng thái thanh toán.",
        "endpoints": [
            ("GET", "/api/ThanhToan", "Danh sách toàn bộ giao dịch thanh toán", "/api/ThanhToan"),
            ("GET", "/api/ThanhToan/1", "Chi tiết giao dịch thanh toán ID = 1", "/api/ThanhToan/1"),
            ("GET", "/api/ThanhToan/datve/1", "Thông tin thanh toán của Đơn vé ID = 1", "/api/ThanhToan/datve/1")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuThanhToan.Data;", "using DichVuThanhToan.Repositories;", "using DichVuThanhToan.Services;"],
        "context": "ThanhToanDbContext",
        "repo": "IThanhToanRepository, ThanhToanRepository",
        "service": "IThanhToanService, ThanhToanService"
    },
    {
        "folder": "DichVuQuanLyVeDienTu",
        "name": "Dịch Vụ Quản Lý Vé Điện Tử & QR",
        "port": 5088,
        "icon": "bi-qr-code-scan",
        "color": "info",
        "table": "dbo.VeDienTu",
        "desc": "Microservice độc lập chịu trách nhiệm sinh vé điện tử, tạo mã QR Code bảo mật và cung cấp API soát vé tại cửa rạp.",
        "endpoints": [
            ("GET", "/api/VeDienTu", "Danh sách toàn bộ vé điện tử đã phát hành", "/api/VeDienTu"),
            ("GET", "/api/VeDienTu/1", "Chi tiết vé điện tử ID = 1", "/api/VeDienTu/1"),
            ("GET", "/api/VeDienTu/datve/1", "Danh sách vé điện tử thuộc Đơn vé ID = 1", "/api/VeDienTu/datve/1")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuQuanLyVeDienTu.Data;", "using DichVuQuanLyVeDienTu.Repositories;", "using DichVuQuanLyVeDienTu.Services;"],
        "context": "VeDienTuDbContext",
        "repo": "IVeDienTuRepository, VeDienTuRepository",
        "service": "IVeDienTuService, VeDienTuService"
    },
    {
        "folder": "DichVuThongBao",
        "name": "Dịch Vụ Thông Báo (Notification Service)",
        "port": 5089,
        "icon": "bi-bell-fill",
        "color": "warning",
        "table": "dbo.ThongBao",
        "desc": "Microservice độc lập chịu trách nhiệm gửi email xác nhận đặt vé, biên lai giao dịch, mã vé QR và thông báo ưu đãi tới khách hàng.",
        "endpoints": [
            ("GET", "/api/ThongBao", "Danh sách tất cả thông báo hệ thống", "/api/ThongBao"),
            ("GET", "/api/ThongBao/1", "Chi tiết thông báo ID = 1", "/api/ThongBao/1"),
            ("GET", "/api/ThongBao/nguoidung/1", "Hộp thư thông báo của Người dùng ID = 1", "/api/ThongBao/nguoidung/1"),
            ("GET", "/api/ThongBao/chua-doc/1", "Số lượng thông báo chưa đọc của Người dùng 1", "/api/ThongBao/chua-doc/1")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuThongBao.Data;", "using DichVuThongBao.Repositories;", "using DichVuThongBao.Services;"],
        "context": "ThongBaoDbContext",
        "repo": "IThongBaoRepository, ThongBaoRepository",
        "service": "IThongBaoService, ThongBaoService"
    },
    {
        "folder": "DichVuDanhGiaPhim",
        "name": "Dịch Vụ Đánh Giá Phim (Review Service)",
        "port": 5090,
        "icon": "bi-star-fill",
        "color": "warning",
        "table": "dbo.DanhGiaPhim",
        "desc": "Microservice độc lập tiếp nhận chấm điểm 1-5 sao, bình luận cảm nhận phim từ khán giả, tính toán điểm trung bình tự động.",
        "endpoints": [
            ("GET", "/api/DanhGiaPhim", "Danh sách toàn bộ đánh giá & nhận xét", "/api/DanhGiaPhim"),
            ("GET", "/api/DanhGiaPhim/phim/1", "Danh sách đánh giá của Phim ID = 1", "/api/DanhGiaPhim/phim/1"),
            ("GET", "/api/DanhGiaPhim/phim/1/thong-ke", "Thống kê phân bổ sao & điểm trung bình Phim 1", "/api/DanhGiaPhim/phim/1/thong-ke")
        ],
        "usings": ["using Microsoft.EntityFrameworkCore;", "using DichVuDanhGiaPhim.Data;", "using DichVuDanhGiaPhim.Repositories;", "using DichVuDanhGiaPhim.Services;"],
        "context": "DanhGiaPhimDbContext",
        "repo": "IDanhGiaPhimRepository, DanhGiaPhimRepository",
        "service": "IDanhGiaPhimService, DanhGiaPhimService"
    }
]

base_dir = r"d:\He_Thong_Dat_Ve_Xem_Phim"

for s in services:
    proj_path = os.path.join(base_dir, s["folder"], "Program.cs")
    
    # Generate rows for table
    table_rows = ""
    for method, path, desc, test_url in s["endpoints"]:
        table_rows += f"""
                                <tr>
                                    <td><span class=""badge bg-success"">{method}</span></td>
                                    <td><span class=""code-pill"">{path}</span></td>
                                    <td class=""small text-secondary"">{desc}</td>
                                    <td class=""text-center"">
                                        <button class=""btn btn-sm btn-outline-info py-0"" onclick=""callApi('{test_url}')"">Gọi</button>
                                    </td>
                                </tr>"""

    usings_code = "\n".join(s["usings"])
    
    code = f"""{usings_code}

var builder = WebApplication.CreateBuilder(args);

// Cấu hình CSDL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<{s["context"]}>(options =>
    options.UseSqlServer(connectionString));

// Dependency Injection
builder.Services.AddScoped<{s["repo"]}>();
builder.Services.AddScoped<{s["service"]}>();

// CORS
builder.Services.AddCors(options =>
{{
    options.AddPolicy("AllowAll", policy =>
    {{
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    }});
}});

builder.Services.AddControllers();

var app = builder.Build();

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// Trang chủ độc lập trực quan khi mở http://localhost:{s["port"]} trực tiếp trên trình duyệt
app.MapGet("/", () => Results.Content(@"<!DOCTYPE html>
<html lang=""vi"">
<head>
    <meta charset=""utf-8"" />
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
    <title>{s["name"]} - Port {s["port"]} (CineBooking Microservice)</title>
    <link rel=""stylesheet"" href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css"" />
    <link rel=""stylesheet"" href=""https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css"" />
    <style>
        body {{ background: #0b0f19; color: #f1f5f9; font-family: system-ui, -apple-system, sans-serif; padding-bottom: 50px; }}
        .hero-header {{ background: linear-gradient(135deg, #0f172a 0%, #1e1b4b 100%); border-bottom: 1px solid #1e293b; padding: 30px 0; }}
        .card-custom {{ background: #131b2e; border: 1px solid #23314d; border-radius: 12px; padding: 20px; }}
        .code-pill {{ background: #070a12; padding: 3px 8px; border-radius: 6px; font-family: monospace; color: #38bdf8; font-size: 0.85rem; border: 1px solid #1e293b; }}
        pre {{ background: #060911; color: #38bdf8; padding: 15px; border-radius: 8px; border: 1px solid #1e293b; max-height: 380px; font-size: 0.85rem; }}
    </style>
</head>
<body>
    <div class=""hero-header mb-4"">
        <div class=""container"">
            <div class=""d-flex flex-wrap justify-content-between align-items-center gap-3"">
                <div>
                    <div class=""d-flex align-items-center gap-2 mb-1"">
                        <i class=""bi {s["icon"]} text-{s["color"]} fs-2""></i>
                        <h2 class=""fw-bold mb-0 text-white"">{s["name"]}</h2>
                        <span class=""badge bg-success"">Port {s["port"]} Độc Lập</span>
                    </div>
                    <p class=""text-secondary mb-0 small"">
                        {s["desc"]}
                    </p>
                </div>
                <div class=""d-flex gap-2"">
                    <a href=""http://localhost:5000"" target=""_blank"" class=""btn btn-outline-info btn-sm"">
                        <i class=""bi bi-diagram-3 me-1""></i>API Gateway (5000)
                    </a>
                    <a href=""http://localhost:5254"" target=""_blank"" class=""btn btn-primary btn-sm"">
                        <i class=""bi bi-ticket-perforated me-1""></i>Web Khách Hàng (5254)
                    </a>
                    <a href=""http://localhost:5074"" target=""_blank"" class=""btn btn-warning btn-sm text-dark fw-bold"">
                        <i class=""bi bi-shield-lock me-1""></i>Web Quản Trị (5074)
                    </a>
                </div>
            </div>
        </div>
    </div>

    <div class=""container"">
        <div class=""row g-4 mb-4"">
            <div class=""col-md-4"">
                <div class=""card-custom text-center py-3"">
                    <div class=""text-secondary small mb-1"">Trạng Thái Dịch Vụ</div>
                    <div class=""fs-4 fw-bold text-success""><i class=""bi bi-check-circle-fill me-1""></i>Đang Hoạt Động</div>
                    <span class=""badge bg-success bg-opacity-25 text-success small mt-1"">Chạy độc lập trên Port {s["port"]}</span>
                </div>
            </div>
            <div class=""col-md-4"">
                <div class=""card-custom text-center py-3"">
                    <div class=""text-secondary small mb-1"">Cơ Sở Dữ Liệu</div>
                    <div class=""fs-5 fw-bold text-white"">SQL Server (ADMIN-PC)</div>
                    <span class=""badge bg-info bg-opacity-25 text-info small mt-1"">Bảng {s["table"]}</span>
                </div>
            </div>
            <div class=""col-md-4"">
                <div class=""card-custom text-center py-3"">
                    <div class=""text-secondary small mb-1"">Chuẩn Giao Tiếp</div>
                    <div class=""fs-5 fw-bold text-warning"">RESTful API / JSON</div>
                    <span class=""badge bg-dark border border-secondary small mt-1"">DTOs & Data Annotations</span>
                </div>
            </div>
        </div>

        <div class=""row g-4"">
            <!-- Left: API Endpoints list -->
            <div class=""col-lg-7"">
                <div class=""card-custom h-100"">
                    <h5 class=""fw-bold text-white mb-3""><i class=""bi bi-list-check text-warning me-2""></i>Danh Sách API Endpoints Hỗ Trợ</h5>
                    <div class=""table-responsive"">
                        <table class=""table table-dark table-hover align-middle mb-0"">
                            <thead>
                                <tr class=""text-secondary"">
                                    <th>Phương thức</th>
                                    <th>Đường dẫn API</th>
                                    <th>Mô tả</th>
                                    <th class=""text-center"">Thử</th>
                                </tr>
                            </thead>
                            <tbody>{table_rows}
                            </tbody>
                        </table>
                    </div>
                </div>
            </div>

            <!-- Right: Interactive Test Console -->
            <div class=""col-lg-5"">
                <div class=""card-custom h-100"">
                    <div class=""d-flex justify-content-between align-items-center mb-2"">
                        <h5 class=""fw-bold text-white mb-0""><i class=""bi bi-terminal-fill text-info me-2""></i>Khung Kết Quả Phản Hồi Trực Tiếp</h5>
                        <span id=""statusBadge"" class=""badge bg-secondary"">Sẵn sàng</span>
                    </div>
                    <p class=""small text-secondary mb-2"">Nhấp vào các nút 'Gọi' bên cạnh để kiểm tra dữ liệu JSON thực tế từ Microservice này:</p>
                    <pre id=""responseViewer"">// Kết quả phản hồi JSON từ CSDL sẽ xuất hiện tại đây...</pre>
                </div>
            </div>
        </div>
    </div>

    <script>
        async function callApi(url) {{
            const badge = document.getElementById('statusBadge');
            const viewer = document.getElementById('responseViewer');
            badge.textContent = 'Đang gọi ' + url + '...';
            badge.className = 'badge bg-warning text-dark';
            viewer.textContent = 'Đang tải dữ liệu từ database...';

            try {{
                const res = await fetch(url);
                const data = await res.json();
                badge.textContent = 'HTTP ' + res.status + ' OK';
                badge.className = res.ok ? 'badge bg-success' : 'badge bg-danger';
                viewer.textContent = JSON.stringify(data, null, 2);
            }} catch (err) {{
                badge.textContent = 'Lỗi kết nối';
                badge.className = 'badge bg-danger';
                viewer.textContent = '// Lỗi: ' + err.message;
            }}
        }}
    </script>
</body>
</html>", "text/html"));

app.Run();
"""
    with open(proj_path, "w", encoding="utf-8") as f:
        f.write(code)
    print(f"Updated {s['folder']}/Program.cs successfully!")

print("All 9 services updated!")
