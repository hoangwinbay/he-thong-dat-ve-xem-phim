using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using CineGo.Grpc.SuatChieu;
using DichVuDatVe.Data;
using DichVuDatVe.GrpcServices;
using DichVuDatVe.Repositories;
using DichVuDatVe.Services;

AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

var builder = WebApplication.CreateBuilder(args);

int httpPort = int.Parse(builder.Configuration["HTTP_PORT"] ?? "5086");
int grpcPort = int.Parse(builder.Configuration["GRPC_PORT"] ?? "6086");
string suatChieuGrpcUrl = builder.Configuration["SUATCHIEU_GRPC_URL"]
    ?? builder.Configuration["GrpcPeers:SuatChieuService"]
    ?? "http://127.0.0.1:6053";

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(httpPort, o => o.Protocols = HttpProtocols.Http1);
    options.ListenAnyIP(grpcPort, o => o.Protocols = HttpProtocols.Http2);
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<DatVeDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IDatVeRepository, DatVeRepository>();
builder.Services.AddScoped<IDatVeService, DatVeService>();

// Đăng ký gRPC Client Liên dịch vụ (C# DichVuDatVe -> Python DichVuQuanLySuatChieu :6053)
builder.Services.AddGrpcClient<SuatChieuGrpc.SuatChieuGrpcClient>(o =>
{
    o.Address = new Uri(suatChieuGrpcUrl);
});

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

builder.Services.AddControllers();

var app = builder.Build();

app.UseCors("AllowAll");
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "DichVuDatVe",
    language = "C# (.NET 8 ASP.NET Core + Grpc.AspNetCore)",
    port = httpPort,
    grpcPort = grpcPort,
    protocol = "gRPC (HTTP/2 + Protobuf)",
    grpcPeers = new { suatChieuService = suatChieuGrpcUrl },
    status = "Running",
    description = "Dịch vụ SOA xử lý Đặt vé, Giữ ghế qua gRPC sang Python SuatChieuGrpc và Phát hành/Soát Vé điện tử QR",
    endpoints = new[] { "/api/DatVe", "/api/VeDienTu" }
}));

app.MapGrpcService<DatVeGatewayGrpcService>();
app.MapGrpcService<DatVeDomainGrpcService>();
app.MapControllers();

app.Run();
