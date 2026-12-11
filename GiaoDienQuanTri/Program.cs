using Microsoft.Extensions.FileProviders;
using GiaoDienQuanTri.Filters;
using GiaoDienQuanTri.Services;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình HTTP Client gọi tới API Gateway (CongKetNoiAPI) kèm JWT Bearer & Correlation-ID
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<GatewayAuthHeaderHandler>();
builder.Services.AddHttpClient<SoaGatewayClient>(client =>
{
    var baseUrl = builder.Configuration["ApiGateway:BaseUrl"] ?? "http://localhost:5005";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(20);
}).AddHttpMessageHandler<GatewayAuthHeaderHandler>();

// Cấu hình Session riêng biệt cho cổng Quản trị (không xung đột cookie với cổng Khách hàng trên localhost)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".CineGo.Admin.Session";
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Áp dụng bộ lọc bắt buộc Đăng nhập & Kiểm tra đúng Vai trò trên toàn bộ GiaoDienQuanTri
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<AdminRoleAuthFilter>();
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Phục vụ ảnh poster phim từ folder Ảnh/ (hỗ trợ cả chạy trực tiếp ở thư mục cha lẫn Docker volume /app/Ảnh)
var anhPath = Path.Combine(builder.Environment.ContentRootPath, "..", "Ảnh");
if (!Directory.Exists(anhPath))
{
    anhPath = Path.Combine(builder.Environment.ContentRootPath, "Ảnh");
}
if (Directory.Exists(anhPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(anhPath),
        RequestPath = "/Ảnh",
        OnPrepareResponse = ctx =>
        {
            ctx.Context.Response.Headers["Cache-Control"] = "no-cache, must-revalidate";
        }
    });
}

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=TrangChu}/{action=Index}/{id?}");

app.Run();
