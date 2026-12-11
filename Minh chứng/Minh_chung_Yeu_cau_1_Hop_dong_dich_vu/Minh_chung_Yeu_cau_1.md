# MINH CHỨNG YÊU CẦU 1: HỢP ĐỒNG DỊCH VỤ

## 1. Yêu cầu đối chiếu
- Mô tả mục đích, thao tác, cách gọi, trường dữ liệu và kiểu dữ liệu, đầu ra, lỗi, điều kiện sử dụng.
- Cung cấp tài liệu API tương ứng công nghệ đã chọn (**RESTful OpenAPI 3.0.3** ở biên API Gateway và **gRPC Protocol Buffers v3 `.proto`** cho giao tiếp nội bộ và liên dịch vụ).

## 2. Danh sách hiện vật minh chứng trong thư mục này
1. `openapi_gateway.yaml`: Đặc tả hợp đồng REST biên **OpenAPI 3.0.3** đầy đủ `components.securitySchemes`, `parameters` (`X-Correlation-Id`, `X-Idempotency-Key`), `schemas` (`StandardError`, `CreateBookingRequest`, `PaymentRequest`...), kiểu dữ liệu và bảng mã lỗi chuẩn (`400`, `401`, `403`, `409`, `503`).
2. `grpc_contracts.md`: Tài liệu mô tả 4 hợp đồng **gRPC `.proto`**, bên gọi (`Client`), bên cung cấp (`Server`), tham số, đầu ra và quy tắc nghiệp vụ.
3. `protos/`: Bộ 04 tệp định nghĩa giao diện chuẩn **Protocol Buffers `syntax = "proto3"`** dùng chung xuyên suốt C#, Python và Node.js:
   - `cinego_gateway.proto` (`CineGoServiceNode`: `CheckHealth`, `InvokeOperation`)
   - `suatchieu_service.proto` (`SuatChieuGrpc`: `KiemTraVaGiuGhe`, `CapNhatTrangThaiGhe`, `LayTomTatSuatChieu`)
   - `datve_service.proto` (`DatVeGrpc`: `LayDonChoThanhToan`, `XacNhanThanhToanVaPhatHanhVe`, `HuyDonKhiHoanTien`)
   - `thongbao_service.proto` (`ThongBaoGrpc`: `GuiThongBaoNoiBo`)
4. `ch2_service_contracts.png`: Sơ đồ kiến trúc hợp đồng dịch vụ Bắc–Nam và Đông–Tây.

## 3. Kết quả kiểm chứng trực tiếp
- Theo kịch bản kiểm thử tích hợp **`TC-01`** (`tests/ket_qua_kiem_thu.json`):
  - `GET http://127.0.0.1:5005/api/gateway/openapi.yaml` → **HTTP 200 OK** (chứa chuẩn `openapi: 3.0.3`).
  - `GET http://127.0.0.1:5005/docs.html` (và `/docs`) → **HTTP 200 OK** (trang xem tài liệu OpenAPI & gRPC trực quan).
  - `GET http://127.0.0.1:5005/api/gateway/health` → **6/6 dịch vụ** phản hồi gRPC `CheckHealth` trạng thái `Running`.
