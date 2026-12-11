# MINH CHỨNG YÊU CẦU 6: TRẠNG THÁI VÀ NHẬT KÝ TRUY VẾT

## 1. Yêu cầu đối chiếu
- Lưu **trạng thái cần thiết** để tra cứu kết quả.
- Dùng **mã yêu cầu (Correlation ID)** hoặc **mã nghiệp vụ (Business Key)** giúp theo dõi một lần xử lý xuyên qua các dịch vụ.

## 2. Cơ chế cài đặt thực tế
1. **Truyền `X-Correlation-Id` xuyên suốt 3 ngôn ngữ qua gRPC `.proto`:**
   - `GatewayLoggingMiddleware.cs` tự sinh hoặc kế thừa header `X-Correlation-Id` (định dạng `CID-yyyyMMddHHmmss-...`) cho mọi yêu cầu đến `CongKetNoiAPI`, gắn phản hồi `X-Correlation-Id`.
   - `ReverseProxyController.cs` gán `CorrelationId` vào trường `correlation_id` của bản tin gRPC `GrpcOperationRequest` gửi tới tất cả dịch vụ C#, Python, Node.js.
   - Các hàm gRPC Đông–Tây (`SuatChieuGrpc`, `DatVeGrpc`, `ThongBaoGrpc`) đều mang trường `correlation_id` và ghi log chuẩn `[CorrelationId=...]` ở từng dịch vụ.
2. **Lưu trạng thái và nhật ký phân tán (`TraceLogStore.cs` & `cinego_traces.jsonl`):**
   - Ghi nhận từng bước xử lý gồm: `Timestamp`, `CorrelationId`, `BusinessKey` (ví dụ `ORDER-15`), `Method`, `Path`, `ServiceId`, `GrpcTarget`, `StatusCode`, `DurationMs`, `Attempts`, `ErrorType`, `UserId`, `UserRole`.
   - Lưu song song trong bộ nhớ vòng (500 bản ghi gần nhất) và tệp nhật ký bền vững `cinego_traces.jsonl`, cho phép tra cứu tức thời qua `GET /api/gateway/traces` hoặc `GET /api/gateway/traces/{correlationId}`.

## 3. Trích xuất nhật ký thực tế từ lần chạy kiểm thử (`cinego_traces.jsonl`)
File `cinego_traces.jsonl` (114 dòng, 36.5 KB) đã ghi nhận chính xác chuỗi xử lý theo cùng `CorrelationId = CID-TEST-8F0F56BC` và `BusinessKey = ORDER-15`:
```json
{"Timestamp":"2026-12-11T09:49:48.7872499Z","CorrelationId":"CID-TEST-8F0F56BC","BusinessKey":"ORDER-15","Method":"POST","Path":"/api/datve","ServiceId":"DichVuDatVe","GrpcTarget":"http://127.0.0.1:6086","StatusCode":201,"DurationMs":538,"Attempts":1,"ErrorType":"","UserId":4,"UserRole":"KhachHang"}
{"Timestamp":"2026-12-11T09:49:53.0556783Z","CorrelationId":"CID-TEST-8F0F56BC","BusinessKey":"ORDER-15","Method":"POST","Path":"/api/thanhtoan/tao-giao-dich","ServiceId":"DichVuThanhToan","GrpcTarget":"http://127.0.0.1:6087","StatusCode":200,"DurationMs":380,"Attempts":1,"ErrorType":"","UserId":4,"UserRole":"KhachHang"}
{"Timestamp":"2026-12-11T09:49:55.1493883Z","CorrelationId":"CID-TEST-8F0F56BC","BusinessKey":"ORDER-15","Method":"POST","Path":"/api/thanhtoan/tao-giao-dich","ServiceId":"DichVuThanhToan","GrpcTarget":"http://127.0.0.1:6087","StatusCode":200,"DurationMs":0,"Attempts":0,"ErrorType":"IdempotencyReplay","UserId":4,"UserRole":"KhachHang"}
{"Timestamp":"2026-12-11T09:50:04.5084096Z","CorrelationId":"CID-RETRY-GET-651606","BusinessKey":null,"Method":"GET","Path":"/api/suatchieu","ServiceId":"DichVuQuanLySuatChieu","GrpcTarget":"http://127.0.0.1:6053","StatusCode":503,"DurationMs":2778,"Attempts":3,"ErrorType":"ConnectionError","UserId":null,"UserRole":null}
{"Timestamp":"2026-12-11T09:50:07.8071832Z","CorrelationId":"CID-NORETRY-711675","BusinessKey":null,"Method":"POST","Path":"/api/datve","ServiceId":"DichVuDatVe","GrpcTarget":"http://127.0.0.1:6086","StatusCode":503,"DurationMs":2792,"Attempts":1,"ErrorType":"ServiceError","UserId":4,"UserRole":"KhachHang"}
```

## 4. Hiện vật đính kèm
- `cinego_traces.jsonl` (nhật ký chạy thực tế 114 bản ghi)
- `TraceLogStore.cs`
- `GatewayLoggingMiddleware.cs`
