using Microsoft.Extensions.FileProviders;
using GiaoDienQuanTri.Services;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình HTTP Client gọi tới API Gateway (CongKetNoiAPI) theo kiến trúc SOA
builder.Services.AddHttpClient<SoaGatewayClient>(client =>
{
    var baseUrl = builder.Configuration["ApiGateway:BaseUrl"] ?? "http://localhost:5000";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Phục vụ ảnh poster phim trực tiếp từ folder Ảnh/ ở thư mục gốc
var anhPath = Path.Combine(builder.Environment.ContentRootPath, "..", "Ảnh");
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

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=TrangChu}/{action=Index}/{id?}");

app.Run();
