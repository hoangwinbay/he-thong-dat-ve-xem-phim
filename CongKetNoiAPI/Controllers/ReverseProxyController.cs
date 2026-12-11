using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using CineGo.Grpc.DatVe;
using CineGo.Grpc.Gateway;
using CongKetNoiAPI.Models;
using CongKetNoiAPI.Services;
using Grpc.Core;

namespace CongKetNoiAPI.Controllers
{
    /// <summary>
    /// Bộ chuyển đổi giao thức biên REST-to-gRPC tích hợp đầy đủ:
    /// 1. Xác thực JWT & Phân quyền RBAC / Chống IDOR ở mức API Gateway
    /// 2. Chống xử lý trùng bằng X-Idempotency-Key (Idempotency Store)
    /// 3. Timeout & Conditional Bounded Retry (chỉ thử lại GET hoặc có Idempotency-Key khi gặp lỗi mạng/timeout)
    /// 4. Phân biệt rạch ròi BusinessError (4xx, retryable=false) vs ConnectionError/TimeoutError (503/504, retryable=true)
    /// 5. Ghi nhật ký truy vết phân tán theo X-Correlation-Id
    /// </summary>
    [ApiController]
    public class ReverseProxyController : ControllerBase
    {
        private readonly IGatewayService _gatewayService;
        private readonly IGrpcChannelPool _grpcPool;
        private readonly JwtValidator _jwtValidator;
        private readonly IdempotencyStore _idempotencyStore;
        private readonly TraceLogStore _traceStore;
        private readonly ILogger<ReverseProxyController> _logger;

        public ReverseProxyController(
            IGatewayService gatewayService,
            IGrpcChannelPool grpcPool,
            JwtValidator jwtValidator,
            IdempotencyStore idempotencyStore,
            TraceLogStore traceStore,
            ILogger<ReverseProxyController> logger)
        {
            _gatewayService = gatewayService;
            _grpcPool = grpcPool;
            _jwtValidator = jwtValidator;
            _idempotencyStore = idempotencyStore;
            _traceStore = traceStore;
            _logger = logger;
        }

        [Route("api/{serviceKey}/{**catchAll}")]
        public async Task Proxy(string serviceKey, string? catchAll)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString()
                ?? $"CID-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..27];

            if (serviceKey.Equals("gateway", StringComparison.OrdinalIgnoreCase) ||
                serviceKey.Equals("aggregation", StringComparison.OrdinalIgnoreCase))
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            var requestPath = $"/api/{serviceKey}";
            var fullPath = string.IsNullOrEmpty(catchAll)
                ? requestPath
                : $"{requestPath}/{catchAll.TrimStart('/')}";
            var service = _gatewayService.MatchRoute(requestPath);

            if (service == null)
            {
                await WriteErrorAsync(404, "RouteNotFound", "BusinessError", false, correlationId,
                    $"Không tìm thấy dịch vụ gRPC tương ứng với tiền tố '/api/{serviceKey}' trên CongKetNoiAPI.", null);
                return;
            }

            string jsonBody = string.Empty;
            if (HttpMethods.IsPost(Request.Method) || HttpMethods.IsPut(Request.Method) || HttpMethods.IsPatch(Request.Method))
            {
                using var reader = new StreamReader(Request.Body, Encoding.UTF8);
                jsonBody = await reader.ReadToEndAsync(HttpContext.RequestAborted);
            }

            // 1. KIỂM TRA XÁC THỰC JWT, PHÂN QUYỀN RBAC & CHỐNG IDOR Ở MỨC API GATEWAY
            JwtClaimsResult? claims = null;
            if (!IsPublicRoute(Request.Method, serviceKey, catchAll))
            {
                claims = _jwtValidator.ValidateAuthorizationHeader(Request.Headers.Authorization.ToString());
                if (!claims.IsValid)
                {
                    RecordTrace(correlationId, null, service, fullPath, 401, 0, 0, "AuthenticationError", null, null);
                    await WriteErrorAsync(401, "UNAUTHORIZED", "AuthenticationError", false, correlationId,
                        claims.ErrorMessage ?? "Yêu cầu Bearer Token hợp lệ.", null);
                    return;
                }

                var authzError = await CheckRbacAndOwnershipAsync(
                    Request.Method, serviceKey, catchAll, jsonBody, claims, correlationId);
                if (authzError != null)
                {
                    RecordTrace(correlationId, null, service, fullPath, 403, 0, 0, "AuthorizationError", claims.UserId, claims.Role);
                    await WriteErrorAsync(403, "FORBIDDEN", "AuthorizationError", false, correlationId,
                        authzError, null);
                    return;
                }
            }

            // 2. KIỂM TRA CHỐNG XỬ LÝ TRÙNG BẰNG X-Idempotency-Key
            var idempotencyKey = Request.Headers.TryGetValue("X-Idempotency-Key", out var ikVal)
                ? ikVal.ToString().Trim()
                : string.Empty;
            var compositeIdemKey = string.IsNullOrEmpty(idempotencyKey)
                ? string.Empty
                : $"{Request.Method.ToUpperInvariant()}:{fullPath.ToLowerInvariant()}:{claims?.UserId ?? 0}:{idempotencyKey}";

            if (!string.IsNullOrEmpty(compositeIdemKey) &&
                HttpMethods.IsPost(Request.Method) &&
                _idempotencyStore.TryGet(compositeIdemKey, out var cached) &&
                cached != null)
            {
                Response.StatusCode = cached.StatusCode;
                Response.Headers["X-Correlation-Id"] = correlationId;
                Response.Headers["X-Idempotency-Replayed"] = "true";
                Response.Headers["X-CineGo-Transport"] = "gRPC-HTTP2-Protobuf";
                Response.ContentType = cached.ContentType;
                await Response.WriteAsync(cached.JsonBody, Encoding.UTF8, HttpContext.RequestAborted);
                RecordTrace(correlationId, ExtractBusinessKey(cached.JsonBody), service, fullPath,
                    cached.StatusCode, 0, 0, "IdempotencyReplay", claims?.UserId, claims?.Role);
                return;
            }

            // 3. CHUẨN BỊ GỌI gRPC VỚI TIMEOUT & BOUNDED CONDITIONAL RETRY
            var targetPath = service.TargetPrefix;
            if (!string.IsNullOrEmpty(catchAll))
            {
                targetPath += $"/{catchAll.TrimStart('/')}";
            }

            var grpcReq = new GrpcOperationRequest
            {
                Method = Request.Method,
                Path = targetPath,
                QueryString = Request.QueryString.HasValue ? Request.QueryString.Value! : string.Empty,
                JsonBody = jsonBody,
                CorrelationId = correlationId,
                IdempotencyKey = idempotencyKey
            };
            if (Request.Headers.TryGetValue("X-Simulate-Fault", out var faultHdr) && !string.IsNullOrWhiteSpace(faultHdr.ToString()))
            {
                grpcReq.Headers["x-simulate-fault"] = faultHdr.ToString().Trim();
            }

            bool isSafeToRetry = HttpMethods.IsGet(Request.Method) || !string.IsNullOrEmpty(idempotencyKey);
            int maxRetries = isSafeToRetry ? 2 : 0;
            int[] backoffMs = { 200, 500 };
            int timeoutSeconds = HttpMethods.IsGet(Request.Method) ? 8 : 15;

            var sw = Stopwatch.StartNew();
            int attempts = 0;

            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                attempts = attempt + 1;
                try
                {
                    var grpcClient = _grpcPool.GetClient(service.GrpcUrl);
                    var reply = await grpcClient.InvokeOperationAsync(
                        grpcReq,
                        deadline: DateTime.UtcNow.AddSeconds(timeoutSeconds),
                        cancellationToken: HttpContext.RequestAborted);

                    sw.Stop();
                    var statusCode = reply.StatusCode > 0 ? reply.StatusCode : StatusCodes.Status200OK;
                    var responseBody = NormalizeErrorBodyIfNeeded(statusCode, reply.JsonBody, correlationId);
                    var contentType = string.IsNullOrWhiteSpace(reply.ContentType)
                        ? "application/json; charset=utf-8"
                        : reply.ContentType;

                    if ((statusCode == 200 || statusCode == 201) && !string.IsNullOrEmpty(compositeIdemKey))
                    {
                        _idempotencyStore.Set(compositeIdemKey, statusCode, contentType, responseBody);
                    }

                    Response.StatusCode = statusCode;
                    Response.Headers["X-CineGo-Transport"] = "gRPC-HTTP2-Protobuf";
                    Response.Headers["X-CineGo-Grpc-Target"] = service.GrpcUrl;
                    Response.Headers["X-Correlation-Id"] = correlationId;
                    Response.Headers["X-Retry-Attempts"] = (attempts - 1).ToString();
                    Response.ContentType = contentType;

                    if (!string.IsNullOrEmpty(responseBody))
                    {
                        await Response.WriteAsync(responseBody, Encoding.UTF8, HttpContext.RequestAborted);
                    }

                    var errType = statusCode >= 500 ? "ServiceError" : (statusCode >= 400 ? "BusinessError" : "");
                    RecordTrace(correlationId, ExtractBusinessKey(responseBody), service, fullPath,
                        statusCode, sw.ElapsedMilliseconds, attempts, errType, claims?.UserId, claims?.Role);
                    return;
                }
                catch (RpcException ex) when (
                    (ex.StatusCode == Grpc.Core.StatusCode.Unavailable || ex.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded) &&
                    attempt < maxRetries)
                {
                    int delay = backoffMs[attempt];
                    _logger.LogWarning(
                        "[CorrelationId={CorrelationId}] [Gateway Retry {Attempt}/{Max}] gRPC tới {Service} gặp {Code}. Thử lại sau {Delay}ms...",
                        correlationId, attempt + 1, maxRetries, service.Name, ex.StatusCode, delay);
                    await Task.Delay(delay, HttpContext.RequestAborted);
                }
                catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
                {
                    sw.Stop();
                    RecordTrace(correlationId, null, service, fullPath, 504, sw.ElapsedMilliseconds, attempts, "TimeoutError", claims?.UserId, claims?.Role);
                    await WriteErrorAsync(504, "GATEWAY_TIMEOUT", "TimeoutError", true, correlationId,
                        $"Hết thời gian chờ ({timeoutSeconds}s) phản hồi gRPC từ '{service.Name}'.", ex.Status.Detail);
                    return;
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    _logger.LogError(ex, "[CorrelationId={CorrelationId}] Lỗi kết nối gRPC tới {ServiceName} ({GrpcUrl})",
                        correlationId, service.Name, service.GrpcUrl);
                    RecordTrace(correlationId, null, service, fullPath, 503, sw.ElapsedMilliseconds, attempts, "ConnectionError", claims?.UserId, claims?.Role);
                    await WriteErrorAsync(503, "SERVICE_UNAVAILABLE", "ConnectionError", true, correlationId,
                        $"Không thể kết nối gRPC tới dịch vụ '{service.Name}' ({service.GrpcUrl}).", ex.Message);
                    return;
                }
            }
        }

        private static bool IsPublicRoute(string method, string serviceKey, string? catchAll)
        {
            var key = serviceKey.ToLowerInvariant();
            var sub = (catchAll ?? "").Trim('/').ToLowerInvariant();

            if (key == "nguoidung" && HttpMethods.IsPost(method))
            {
                return sub is "dang-nhap" or "dang-ky" or "dang-xuat";
            }

            if (HttpMethods.IsGet(method))
            {
                return key is "phim" or "danhgia" or "suatchieu" or "phongchieu" or "ghe";
            }

            return false;
        }

        private async Task<string?> CheckRbacAndOwnershipAsync(
            string method, string serviceKey, string? catchAll, string jsonBody,
            JwtClaimsResult claims, string correlationId)
        {
            var key = serviceKey.ToLowerInvariant();
            var sub = (catchAll ?? "").Trim('/').ToLowerInvariant();
            var segments = string.IsNullOrEmpty(sub) ? Array.Empty<string>() : sub.Split('/');
            bool isAdmin = string.Equals(claims.Role, "QuanTri", StringComparison.OrdinalIgnoreCase);
            bool isStaff = isAdmin || string.Equals(claims.Role, "NhanVien", StringComparison.OrdinalIgnoreCase);

            // 1. Nhóm người dùng
            if (key == "nguoidung")
            {
                if (segments.Length == 0 && HttpMethods.IsGet(method))
                    return isAdmin ? null : "Chỉ Quản trị viên (QuanTri) mới được xem danh sách toàn bộ người dùng.";
                if (segments.Length == 2 && segments[1] == "phan-quyen")
                    return isAdmin ? null : "Chỉ Quản trị viên (QuanTri) mới được phép phân quyền người dùng.";
                if (segments.Length == 1 && HttpMethods.IsDelete(method))
                    return isAdmin ? null : "Chỉ Quản trị viên (QuanTri) mới được xóa tài khoản.";

                if (segments.Length >= 1 && int.TryParse(segments[0], out int targetUid))
                {
                    if (!isAdmin && targetUid != claims.UserId)
                        return $"Truy cập dữ liệu ngoài phạm vi được cấp: Bạn chỉ có thể thao tác trên hồ sơ của chính mình (#{claims.UserId}).";
                }
                return null;
            }

            // 2. Nhóm Danh mục (Phim, Suất chiếu, Phòng chiếu, Ghế): sửa đổi chỉ dành cho NhanVien/QuanTri
            if (key is "phim" or "suatchieu" or "phongchieu" or "ghe")
            {
                if (!HttpMethods.IsGet(method) && !isStaff)
                    return "Chỉ Nhân viên hoặc Quản trị viên mới được phép thay đổi dữ liệu phim, phòng chiếu, suất chiếu và ghế.";
                return null;
            }

            // 3. Đánh giá phim: KhachHang chỉ được gửi đánh giá bằng đúng MaNguoiDung của mình
            if (key == "danhgia")
            {
                if (HttpMethods.IsPost(method) && !isStaff)
                {
                    var bodyUid = TryGetJsonInt(jsonBody, "maNguoiDung");
                    if (bodyUid.HasValue && bodyUid.Value != claims.UserId)
                        return "Không được phép gửi đánh giá dưới danh nghĩa tài khoản khác.";
                }
                if (HttpMethods.IsDelete(method) && !isStaff)
                    return "Chỉ Nhân viên hoặc Quản trị viên mới có quyền xóa bình luận đánh giá.";
                return null;
            }

            // 4. Đặt vé
            if (key == "datve")
            {
                if (segments.Length == 0 && HttpMethods.IsGet(method))
                    return isStaff ? null : "Khách hàng không được phép xem danh sách đơn đặt vé toàn rạp (chỉ được xem lịch sử cá nhân).";

                if (segments.Length == 0 && HttpMethods.IsPost(method) && !isStaff)
                {
                    var bodyUid = TryGetJsonInt(jsonBody, "maNguoiDung");
                    if (bodyUid.HasValue && bodyUid.Value != claims.UserId)
                        return "Không được phép tạo đơn đặt vé cho tài khoản người dùng khác.";
                    return null;
                }

                if (segments.Length == 2 && segments[0] == "nguoidung" && int.TryParse(segments[1], out int uid))
                {
                    if (!isStaff && uid != claims.UserId)
                        return $"Truy cập dữ liệu ngoài phạm vi được cấp: Bạn không thể xem lịch sử đặt vé của người dùng #{uid}.";
                    return null;
                }

                if (segments.Length >= 1 && int.TryParse(segments[0], out int maDatVe))
                {
                    if ((HttpMethods.IsPut(method) || HttpMethods.IsDelete(method)) && !isStaff)
                        return "Khách hàng không có quyền ép trạng thái hoặc xóa đơn đặt vé.";

                    if (!isStaff)
                    {
                        var ownerError = await EnsureOrderOwnerAsync(maDatVe, claims.UserId, correlationId);
                        if (ownerError != null) return ownerError;
                    }
                }
                return null;
            }

            // 5. Vé điện tử QR
            if (key == "vedientu")
            {
                if (segments.Length == 0 && HttpMethods.IsGet(method))
                    return isStaff ? null : "Chỉ Nhân viên hoặc Quản trị viên mới được xem toàn bộ vé điện tử.";
                if (segments.Length >= 1 && segments[0] is "soat-ve" or "qr")
                    return isStaff ? null : "Chỉ Nhân viên hoặc Quản trị viên mới có quyền quét/soát vé QR tại rạp.";
                if (segments.Length == 2 && segments[1] == "huy" && !isStaff)
                    return "Chỉ Nhân viên hoặc Quản trị viên mới có quyền hủy vé điện tử trực tiếp.";

                if (segments.Length == 2 && segments[0] is "datve" or "phat-hanh" && int.TryParse(segments[1], out int maDatVe))
                {
                    if (!isStaff)
                    {
                        var ownerError = await EnsureOrderOwnerAsync(maDatVe, claims.UserId, correlationId);
                        if (ownerError != null) return ownerError;
                    }
                    return null;
                }

                if (segments.Length == 1 && int.TryParse(segments[0], out int maVe))
                {
                    if (!HttpMethods.IsGet(method))
                        return isStaff ? null : "Chỉ Nhân viên hoặc Quản trị viên mới có quyền thao tác trực tiếp trên vé điện tử.";
                    if (!isStaff)
                    {
                        var ownerError = await EnsureTicketOwnerAsync(maVe, claims.UserId, correlationId);
                        if (ownerError != null) return ownerError;
                    }
                    return null;
                }

                return null;
            }

            // 6. Thanh toán & Hoàn tiền
            if (key == "thanhtoan")
            {
                if (segments.Length == 0 && HttpMethods.IsGet(method))
                    return isStaff ? null : "Khách hàng không được phép xem toàn bộ giao dịch thanh toán của hệ thống.";
                if (segments.Length == 2 && segments[1] == "hoan-tien")
                    return isStaff ? null : "Chỉ Nhân viên hoặc Quản trị viên mới có quyền hoàn tiền giao dịch.";

                if (segments.Length == 1 && segments[0] == "tao-giao-dich" && !isStaff)
                {
                    var bodyOrderId = TryGetJsonInt(jsonBody, "maDatVe");
                    if (bodyOrderId.HasValue)
                    {
                        var ownerError = await EnsureOrderOwnerAsync(bodyOrderId.Value, claims.UserId, correlationId);
                        if (ownerError != null) return ownerError;
                    }
                    return null;
                }

                if (segments.Length == 1 && segments[0] == "tra-cuu" && !isStaff)
                {
                    if (Request.Query.TryGetValue("maDatVe", out var qOrder) && int.TryParse(qOrder.ToString(), out int qMaDatVe) && qMaDatVe > 0)
                    {
                        var ownerError = await EnsureOrderOwnerAsync(qMaDatVe, claims.UserId, correlationId);
                        if (ownerError != null) return ownerError;
                    }
                    else
                    {
                        return "Khách hàng vui lòng cung cấp mã đơn đặt vé của mình khi tra cứu giao dịch.";
                    }
                    return null;
                }

                if (segments.Length == 2 && segments[0] is "datve" or "doi-soat" && int.TryParse(segments[1], out int maDatVe))
                {
                    if (!isStaff)
                    {
                        var ownerError = await EnsureOrderOwnerAsync(maDatVe, claims.UserId, correlationId);
                        if (ownerError != null) return ownerError;
                    }
                    return null;
                }
                return null;
            }

            // 7. Thông báo
            if (key == "thongbao")
            {
                if (segments.Length == 0 && (HttpMethods.IsGet(method) || HttpMethods.IsPost(method)))
                    return isStaff ? null : "Chỉ Nhân viên hoặc Quản trị viên mới được xem toàn bộ hoặc gửi thông báo thủ công.";
                if (segments.Length == 1 && segments[0] == "gui-tat-ca")
                    return isStaff ? null : "Chỉ Nhân viên hoặc Quản trị viên mới được phát sóng thông báo toàn hệ thống.";
                if (segments.Length == 1 && HttpMethods.IsDelete(method) && !isStaff)
                    return "Chỉ Nhân viên hoặc Quản trị viên mới có quyền xóa thông báo.";

                if (segments.Length >= 2 && segments[0] is "nguoidung" or "chua-doc" && int.TryParse(segments[1], out int uid))
                {
                    if (!isStaff && uid != claims.UserId)
                        return $"Truy cập dữ liệu ngoài phạm vi được cấp: Bạn không thể xem hộp thư của người dùng #{uid}.";
                }
                return null;
            }

            return null;
        }

        private async Task<string?> EnsureOrderOwnerAsync(int maDatVe, int expectedUserId, string correlationId)
        {
            var datVeService = _gatewayService.GetRegisteredServices()
                .FirstOrDefault(s => s.Id.Equals("DichVuDatVe", StringComparison.OrdinalIgnoreCase));
            if (datVeService == null || string.IsNullOrWhiteSpace(datVeService.GrpcUrl))
                return null;

            try
            {
                var client = _grpcPool.GetDatVeClient(datVeService.GrpcUrl);
                var reply = await client.LayDonChoThanhToanAsync(
                    new DonDatVeIdRequest { MaDatVe = maDatVe, CorrelationId = correlationId },
                    deadline: DateTime.UtcNow.AddSeconds(4));

                if (reply.TonTai && reply.MaNguoiDung != expectedUserId)
                {
                    return $"Truy cập dữ liệu ngoài phạm vi được cấp: Đơn đặt vé #{maDatVe} thuộc về người dùng khác, bạn không có quyền thao tác.";
                }
            }
            catch
            {
                // Nếu kiểm tra gRPC tạm gián đoạn sẽ do bước proxy chính xử lý lỗi 503/504
            }
            return null;
        }

        private async Task<string?> EnsureTicketOwnerAsync(int maVe, int expectedUserId, string correlationId)
        {
            var datVeService = _gatewayService.GetRegisteredServices()
                .FirstOrDefault(s => s.Id.Equals("DichVuDatVe", StringComparison.OrdinalIgnoreCase));
            if (datVeService == null || string.IsNullOrWhiteSpace(datVeService.GrpcUrl))
                return null;

            try
            {
                var client = _grpcPool.GetClient(datVeService.GrpcUrl);
                var reply = await client.InvokeOperationAsync(
                    new CineGo.Grpc.Gateway.GrpcOperationRequest
                    {
                        Method = "GET",
                        Path = $"/api/VeDienTu/{maVe}",
                        QueryString = "",
                        JsonBody = "",
                        CorrelationId = correlationId
                    },
                    deadline: DateTime.UtcNow.AddSeconds(4));

                if (reply.StatusCode == 200)
                {
                    var maDatVe = TryGetJsonInt(reply.JsonBody, "maDatVe");
                    if (maDatVe.HasValue)
                    {
                        var ownerError = await EnsureOrderOwnerAsync(maDatVe.Value, expectedUserId, correlationId);
                        if (ownerError != null)
                        {
                            return $"Truy cập dữ liệu ngoài phạm vi được cấp: Vé điện tử #{maVe} thuộc về người dùng khác, bạn không có quyền xem.";
                        }
                    }
                }
            }
            catch
            {
                // Nếu kiểm tra gRPC tạm gián đoạn sẽ do bước proxy chính xử lý lỗi 503/504
            }
            return null;
        }

        private static int? TryGetJsonInt(string json, string propName)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    if (string.Equals(p.Name, propName, StringComparison.OrdinalIgnoreCase))
                    {
                        if (p.Value.ValueKind == JsonValueKind.Number && p.Value.TryGetInt32(out int v))
                            return v;
                    }
                }
            }
            catch { }
            return null;
        }

        private static string? ExtractBusinessKey(string json)
        {
            var id = TryGetJsonInt(json, "maDatVe") ?? TryGetJsonInt(json, "maThanhToan");
            return id.HasValue ? $"ORDER-{id.Value}" : null;
        }

        private static string NormalizeErrorBodyIfNeeded(int statusCode, string body, string correlationId)
        {
            if (statusCode < 400 || string.IsNullOrWhiteSpace(body)) return body;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return body;
                if (doc.RootElement.TryGetProperty("errorType", out _)) return body;

                var dict = JsonSerializer.Deserialize<Dictionary<string, object?>>(body) ?? new();
                dict["errorType"] = statusCode >= 500 ? "ServiceError" : "BusinessError";
                dict["retryable"] = statusCode >= 500;
                dict["correlationId"] = correlationId;
                return JsonSerializer.Serialize(dict);
            }
            catch
            {
                return body;
            }
        }

        private async Task WriteErrorAsync(
            int statusCode, string errorCode, string errorType, bool retryable,
            string correlationId, string message, string? detail)
        {
            Response.StatusCode = statusCode;
            Response.Headers["X-Correlation-Id"] = correlationId;
            Response.ContentType = "application/json; charset=utf-8";
            await Response.WriteAsJsonAsync(new
            {
                errorCode,
                errorType,
                retryable,
                correlationId,
                message,
                detail
            }, HttpContext.RequestAborted);
        }

        private void RecordTrace(
            string correlationId, string? businessKey, ServiceRouteConfig service, string path,
            int statusCode, long durationMs, int attempts, string errorType, int? userId, string? userRole)
        {
            _traceStore.Record(new GatewayTraceEntry
            {
                Timestamp = DateTime.UtcNow.ToString("O"),
                CorrelationId = correlationId,
                BusinessKey = businessKey,
                Method = Request.Method,
                Path = path,
                ServiceId = service.Id,
                GrpcTarget = service.GrpcUrl,
                StatusCode = statusCode,
                DurationMs = durationMs,
                Attempts = attempts,
                ErrorType = errorType,
                UserId = userId,
                UserRole = userRole
            });
        }
    }
}
