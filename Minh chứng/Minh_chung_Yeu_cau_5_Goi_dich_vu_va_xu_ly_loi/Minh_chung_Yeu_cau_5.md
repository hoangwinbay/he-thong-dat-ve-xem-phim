# MINH CHỨNG YÊU CẦU 5: GỌI DỊCH VỤ VÀ XỬ LÝ LỖI

## 1. Yêu cầu đối chiếu
- Thiết lập **giới hạn thời gian chờ (Timeout)**.
- **Phân biệt rõ lỗi nghiệp vụ với lỗi kết nối**.
- Khi thử lại (Retry), **phải có điều kiện, giới hạn và cách tránh xử lý trùng phù hợp (Idempotency)**.

## 2. Cơ chế thiết kế và cài đặt thực tế
1. **Giới hạn thời gian chờ (Timeout / gRPC Deadline):**
   - API Gateway `CongKetNoiAPI` (`ReverseProxyController.cs`): Deadline `8 giây` cho `GET` và `15 giây` cho `POST`/`PUT`.
   - Giao tiếp gRPC Đông–Tây giữa `DichVuDatVe` (C#) → `DichVuQuanLySuatChieu` (Python) và giữa `DichVuThanhToan` (Node.js) → `DichVuDatVe` (C#) / `DichVuThongBao` (Node.js): Deadline `6–8 giây`.
2. **Phân biệt rạch ròi Lỗi nghiệp vụ với Lỗi kết nối / Timeout:**
   - **Lỗi nghiệp vụ (`400 Bad Request` / `409 Conflict`):** Trả JSON chuẩn `{ "errorType": "BusinessError", "errorCode": "...", "retryable": false, "correlationId": "...", "message": "..." }` — tuyệt đối **không retry**.
   - **Lỗi kết nối / quá giờ (`503 ServiceUnavailable` / `504 GatewayTimeout`):** Khi dịch vụ gRPC đích mất kết nối (`StatusCode.Unavailable`) hoặc hết thời gian (`DeadlineExceeded`), hệ thống trả `{ "errorType": "ConnectionError" | "TimeoutError", "retryable": true, "correlationId": "...", "message": "..." }`.
3. **Retry có điều kiện và giới hạn (Bounded Conditional Retry):**
   - Tối đa **2 lần thử lại** (tổng cộng 3 lần gọi: `attempts = 3`) với thời gian chờ tăng dần **`200ms → 500ms`**.
   - **Điều kiện kích hoạt:** CHỈ thử lại khi gặp mã lỗi kết nối/timeout tạm thời (`UNAVAILABLE`, `DEADLINE_EXCEEDED`) VÀ CHỈ áp dụng cho **`GET` an toàn** hoặc **`POST` có đính kèm header `X-Idempotency-Key`**. Các lệnh `POST` ghi dữ liệu không có `X-Idempotency-Key` thất bại ngay ở lần đầu (`attempts = 1`) để tránh rủi ro tạo trùng dữ liệu.
4. **Cơ chế chống xử lý trùng (Idempotency Key Deduplication):**
   - `IdempotencyStore.cs` tại Gateway (TTL 15 phút) và bộ đệm `idempotencyCache` trong `DichVuThanhToan_server.js` lưu kết quả thành công `2xx` theo khóa `X-Idempotency-Key`. Nếu client/mạng gửi lặp lại yêu cầu thanh toán với cùng khóa, hệ thống trả ngay biên lai cũ cùng header `X-Idempotency-Replayed: true` mà không trừ tiền hay sinh thêm thông báo.

## 3. Kết quả kiểm chứng tự động (`TC-11`, `TC-13`)
- **`TC-11` PASS (Idempotency Replay):** Gửi lặp lại `POST /api/thanhtoan/tao-giao-dich` với cùng `X-Idempotency-Key=IDEM-PAY-15-a8a4b4` → lần 2 trả `HTTP 200`, `X-Idempotency-Replayed: true`, giữ nguyên `MaThanhToan=#11`, số thông báo chưa đọc giữ nguyên là `4`.
- **`TC-13` PASS (Mô phỏng tắt dịch vụ `DichVuQuanLySuatChieu`):**
  - `GET /api/suatchieu` (`CID-RETRY-GET-651606`) tự động thử lại đủ 2 lần (`Attempts: 3`, mất `2778ms`) rồi mới trả `503 ConnectionError (retryable: true)`.
  - `POST /api/datve` **không có** `X-Idempotency-Key` (`CID-NORETRY-711675`) không thử lại tại Gateway (`Attempts: 1`) và trả `503`.
  - `POST /api/datve` **có** `X-Idempotency-Key` trả `503 retryable: true`; khi dịch vụ bật lại toàn bộ hệ thống tự phục hồi bình thường.

## 4. Hiện vật đính kèm
- `IdempotencyStore.cs`
- `DichVuThanhToan_server.js` (cài đặt `callGrpcWithRetry`, `mapGrpcErrorToHttp` và `idempotencyCache`)
- (Kèm logic trong `CongKetNoiAPI/Controllers/ReverseProxyController.cs` và `DichVuDatVe/Services/DatVeService.cs`).
