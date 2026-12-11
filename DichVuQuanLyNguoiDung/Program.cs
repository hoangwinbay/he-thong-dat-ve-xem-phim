using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using DichVuQuanLyNguoiDung.Data;
using DichVuQuanLyNguoiDung.GrpcServices;
using DichVuQuanLyNguoiDung.Repositories;
using DichVuQuanLyNguoiDung.Services;

var builder = WebApplication.CreateBuilder(args);

int httpPort = int.Parse(builder.Configuration["HTTP_PORT"] ?? "5244");
int grpcPort = int.Parse(builder.Configuration["GRPC_PORT"] ?? "6244");

builder.WebHost.ConfigureKestrel(options =>
{
    // Cổng HTTP/1.1 phục vụ chẩn đoán / Swagger nội bộ
    options.ListenAnyIP(httpPort, o => o.Protocols = HttpProtocols.Http1);
    // Cổng HTTP/2 (h2c) chuyên dụng cho giao tiếp nhị phân gRPC
    options.ListenAnyIP(grpcPort, o => o.Protocols = HttpProtocols.Http2);
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<NguoiDungDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<INguoiDungRepository, NguoiDungRepository>();
builder.Services.AddScoped<INguoiDungService, NguoiDungService>();

builder.Services.AddHttpClient("LocalLoopback", client =>
{
    client.BaseAddress = new Uri($"http://127.0.0.1:{httpPort}");
});

builder.Services.AddGrpc();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressModelStateInvalidFilter = true;
    });

var app = builder.Build();

app.UseCors("AllowAll");
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "DichVuQuanLyNguoiDung",
    language = "C# (.NET 8 ASP.NET Core + Grpc.AspNetCore)",
    port = httpPort,
    grpcPort = grpcPort,
    protocol = "gRPC (HTTP/2 + Protobuf)",
    status = "Running",
    description = "Dịch vụ SOA Quản lý Người dùng, Xác thực PBKDF2-SHA256 và Phân quyền (gRPC Enabled)",
    endpoints = new[] { "/api/QuanLyNguoiDung" }
}));

app.MapGrpcService<NguoiDungGatewayGrpcService>();
app.MapControllers();

app.Run();
