# BẢNG PHÂN CÔNG CÔNG VIỆC, MINH CHỨNG ĐÓNG GÓP VÀ TỰ ĐÁNH GIÁ THÀNH VIÊN
**Đề tài:** Hệ thống Đặt Vé Xem Phim Rạp CineGo theo Kiến trúc Hướng Dịch vụ Đa ngôn ngữ (Polyglot SOA + gRPC)

> **Lưu ý khi nộp bài:** Điền họ tên và mã sinh viên thực tế của các thành viên trong nhóm vào các cột tương ứng dưới đây (trường hợp nhóm làm cá nhân hoặc ít hơn 4 người thì gộp phần việc tương ứng cho từng thành viên).

---

## 1. Bảng phân công nhiệm vụ và minh chứng đóng góp theo thành viên

| STT | Họ và Tên (Mã SV) | Vai trò & Nhóm công việc đảm nhiệm | Các tệp mã nguồn & Hiện vật minh chứng đóng góp cụ thể | Tỷ lệ đóng góp | Điểm tự đánh giá (/10) |
| :--- | :--- | :--- | :--- | :---: | :---: |
| **1** | *(Thành viên 1 — Nhóm trưởng)* | **Kiến trúc SOA/gRPC, API Gateway (`CongKetNoiAPI`), Bảo mật JWT/RBAC & Truy vết** | • Bộ 4 hợp đồng `.proto`: `protos/*.proto`<br>• Cổng API Gateway: `CongKetNoiAPI/Controllers/ReverseProxyController.cs`, `GatewayController.cs`, `AggregationController.cs`<br>• Bảo mật & Truy vết: `JwtValidator.cs`, `IdempotencyStore.cs`, `TraceLogStore.cs`, `GatewayLoggingMiddleware.cs`<br>• Tổng hợp báo cáo Word & Sơ đồ kiến trúc | ...% | .../10 |
| **2** | *(Thành viên 2)* | **Dịch vụ C# (`DichVuQuanLyNguoiDung` & `DichVuDatVe`), Máy trạng thái & Vé điện tử QR** | • Xác thực PBKDF2 & JWT HS256: `DichVuQuanLyNguoiDung/Services/NguoiDungService.cs`, `JwtTokenHelper.cs`<br>• Đặt vé, Máy trạng thái, Xử lý bù & Soát vé QR: `DichVuDatVe/Services/DatVeService.cs`, `BusinessRuleException.cs`, `DatVeDomainGrpcService.cs`, `VeDienTuController.cs`<br>• Chuẩn hóa CSDL 14 bảng: `Tao_CSDL.sql`, `CSDL_DatVeXemPhim_InsertData.sql` | ...% | .../10 |
| **3** | *(Thành viên 3)* | **Dịch vụ Python FastAPI/gRPC (`DichVuQuanLyPhim`, `DichVuQuanLySuatChieu`) & Dịch vụ Node.js (`DichVuThanhToan`, `DichVuThongBao`)** | • Python Phim & Đánh giá 5 sao: `DichVuQuanLyPhim/app.py`<br>• Python Suất chiếu, Phòng & Khóa đồng thời `UPDLOCK`: `DichVuQuanLySuatChieu/app.py`<br>• Node.js Thanh toán 2 pha `ChoXuLy -> doi-soat`, Retry & Bù: `DichVuThanhToan/server.js`<br>• Node.js Thông báo gRPC: `DichVuThongBao/server.js` | ...% | .../10 |
| **4** | *(Thành viên 4)* | **Giao diện Web MVC (`GiaoDienKhachHang`, `GiaoDienQuanTri`), Docker & Kiểm thử tự động** | • Web Khách hàng & Chống IDOR: `GiaoDienKhachHang/Controllers/*`, `GatewayAuthHeaderHandler.cs`<br>• Web Quản trị RBAC & Soát QR: `GiaoDienQuanTri/Filters/AdminRoleAuthFilter.cs`, `QuanLyDatVeController.cs`<br>• Docker 11 containers: `docker-compose.yml`, `*/Dockerfile`, `ChayHeThong.ps1`<br>• Kiểm thử tự động 18 kịch bản & Postman: `tests/test_integration_soa_grpc.py`, `docs/CineGo_SOA_gRPC.postman_collection.json` | ...% | .../10 |

---

## 2. Tự đánh giá chung của nhóm đối với sản phẩm

- **Điểm mạnh đạt được:**
  - Giao tiếp đa ngôn ngữ thực chất qua **gRPC HTTP/2 + Protocol Buffers** giữa C# (.NET 8), Python (FastAPI + `grpc.aio`) và Node.js (`@grpc/grpc-js`), đứng sau Cổng chuyển đổi & kiểm soát trung tâm `CongKetNoiAPI`.
  - Giải quyết đầy đủ **4/4 tình huống đặc thù** (khóa đồng thời `UPDLOCK`, chống lặp `X-Idempotency-Key`, xử lý bù khi lỗi giữa quy trình, gia hạn/hủy/hoàn tiền theo trạng thái) và **cơ chế tra cứu/đối soát trạng thái chưa rõ `ChoXuLy` (`GET /api/thanhtoan/tra-cuu`, `POST /api/thanhtoan/doi-soat/{maDatVe}`)** khi chậm phản hồi.
  - Kiểm thử tích hợp tự động đạt **18/18 PASS** trên tiến trình chạy thật kết nối SQL Server.
- **Hạn chế & hướng hoàn thiện:**
  - Có thể nâng cấp thêm mã hóa mTLS cho các kênh gRPC nội bộ và dùng Message Broker (RabbitMQ/Kafka) thay thế hoàn toàn gọi đồng bộ khi mở rộng đa cụm rạp.
