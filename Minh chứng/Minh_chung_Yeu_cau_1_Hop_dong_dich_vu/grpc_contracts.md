# Tài liệu Hợp đồng Dịch vụ gRPC (Protocol Buffers v3) — Hệ thống CineGo

Hệ thống CineGo sử dụng giao thức **gRPC trên nền HTTP/2 (RFC 9113)** kết hợp định dạng tuần tự hóa nhị phân **Protocol Buffers (`syntax = "proto3"`)** cho toàn bộ giao tiếp từ API Gateway xuống 6 dịch vụ và giao tiếp trực tiếp giữa các dịch vụ nghiệp vụ.

## 1. Hợp đồng Bắc–Nam: `protos/cinego_gateway.proto` (`CineGoServiceNode`)
- **Bên gọi:** `CongKetNoiAPI` (C# .NET 8, Port `5005`) qua `GrpcChannelPool`.
- **Bên cung cấp:** Toàn bộ 06 dịch vụ (`:6244`, `:6081`, `:6053`, `:6086`, `:6087`, `:6089`).
- **Thao tác:**
  1. `CheckHealth(HealthCheckRequest) returns (HealthCheckReply)`: Thăm dò trạng thái sống thực tế của dịch vụ gRPC.
  2. `InvokeOperation(GrpcOperationRequest) returns (GrpcOperationReply)`: Đóng gói `method`, `path`, `query_string`, `json_body`, `correlation_id`, `idempotency_key`; trả về `status_code`, `json_body`, `error_type`, `correlation_id`.

## 2. Hợp đồng Đông–Tây 1: `protos/suatchieu_service.proto` (`SuatChieuGrpc`)
- **Bên cung cấp:** `DichVuQuanLySuatChieu` (Python FastAPI + `grpc.aio`, gRPC Port `6053`).
- **Bên gọi:** `DichVuDatVe` (C# .NET 8, gRPC Port `6086`) kèm Bounded Conditional Retry (tối đa 2 lần, backoff 200ms/500ms, deadline 6s).
- **Thao tác & Quy tắc nghiệp vụ:**
  1. `KiemTraVaGiuGhe(GiuGheRequest) returns (GiuGheReply)`: Tự động giải phóng ghế giữ quá hạn 10 phút, kiểm tra tranh chấp (nếu trùng trả `thanh_cong=false` -> HTTP `400 BusinessError`, không retry), khóa ghế sang `DangGiu`.
  2. `CapNhatTrangThaiGhe(CapNhatTrangThaiGheRequest) returns (CapNhatTrangThaiGheReply)`: Chốt `DaDat` hoặc nhả về `Trong`.
  3. `LayTomTatSuatChieu(SuatChieuIdRequest) returns (TomTatSuatChieuReply)`.

## 3. Hợp đồng Đông–Tây 2: `protos/datve_service.proto` (`DatVeGrpc`)
- **Bên cung cấp:** `DichVuDatVe` (C# .NET 8, gRPC Port `6086`).
- **Bên gọi:** `DichVuThanhToan` (Node.js `@grpc/grpc-js`, gRPC Port `6087`) & `CongKetNoiAPI` (kiểm tra chủ sở hữu chống IDOR).
- **Thao tác:**
  1. `LayDonChoThanhToan(DonDatVeIdRequest)`: Kiểm tra đơn tồn tại, `ma_nguoi_dung`, `tong_tien` và `trang_thai`.
  2. `XacNhanThanhToanVaPhatHanhVe(XacNhanThanhToanRequest)`: Thực thi máy trạng thái `ChoThanhToan -> DaThanhToan`, gọi tiếp sang Python `SuatChieuGrpc` khóa ghế `DaDat`, phát hành lũy đẳng bộ mã QR `CINEGO-...`.
  3. `HuyDonKhiHoanTien(HoanTienDonRequest)`: Chuyển `DaThanhToan -> DaHuy`, vô hiệu hóa vé QR, gọi tiếp Python nhả ghế về `Trong`.

## 4. Hợp đồng Đông–Tây 3: `protos/thongbao_service.proto` (`ThongBaoGrpc`)
- **Bên cung cấp:** `DichVuThongBao` (Node.js `@grpc/grpc-js`, gRPC Port `6089`).
- **Bên gọi:** `DichVuThanhToan` (Node.js, gRPC Port `6087`).
- **Thao tác:** `GuiThongBaoNoiBo(GuiThongBaoRequest)`: Tự động ghi thông báo xác nhận đặt vé & mã QR vào hộp thư của khách hàng kèm `correlation_id`.
