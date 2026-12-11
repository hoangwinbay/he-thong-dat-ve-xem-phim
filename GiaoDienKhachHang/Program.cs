using Microsoft.Extensions.FileProviders;
using GiaoDienKhachHang.Services;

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

// Cấu hình Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".CineGo.Customer.Session";
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Cấu hình MVC Controllers with Views
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Cấu hình pipeline HTTP request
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
