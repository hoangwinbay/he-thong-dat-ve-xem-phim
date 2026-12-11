using CongKetNoiAPI.Middlewares;
using CongKetNoiAPI.Services;

// Cho phép gRPC Client gọi HTTP/2 không mã hóa TLS (h2c) trong mạng nội bộ / Docker
AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.WriteIndented = true;
    });

// Đăng ký Pool kênh gRPC HTTP/2, JWT Validator, Idempotency Store, Trace Log Store và Aggregator
builder.Services.AddSingleton<IGrpcChannelPool, GrpcChannelPool>();
builder.Services.AddSingleton<IGatewayService, GatewayService>();
builder.Services.AddSingleton<JwtValidator>();
builder.Services.AddSingleton<IdempotencyStore>();
builder.Services.AddSingleton<TraceLogStore>();
builder.Services.AddScoped<IGatewayAggregatorService, GatewayAggregatorService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAllOrigins", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("AllowAllOrigins");
app.UseMiddleware<GatewayLoggingMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.MapGet("/docs", () => Results.Redirect("/docs.html"));
app.MapControllers();

app.Run();
