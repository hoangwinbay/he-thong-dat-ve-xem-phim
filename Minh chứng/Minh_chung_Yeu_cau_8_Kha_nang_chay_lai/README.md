# Hệ thống Đặt Vé Xem Phim Rạp CineGo — Polyglot SOA + gRPC (HTTP/2 + Protobuf)

Hệ thống đặt vé xem phim cho tổ hợp 1 rạp duy nhất (**Rạp Chiếu Phim CineGo**) theo kiến trúc Hướng Dịch vụ Đa ngôn ngữ (Polyglot SOA): **C# (.NET 8) • Python (FastAPI + grpc.aio) • Node.js (Express + @grpc/grpc-js)** giao tiếp qua **gRPC HTTP/2 + Protocol Buffers v3** và **CongKetNoiAPI Gateway (:5005)**.

---

## 1. Kiến trúc & Thứ tự khởi động chuẩn

1. **Cơ sở dữ liệu SQL Server (`CSDL_DatVeXemPhim` — 14 bảng chuẩn hóa 3NF/BCNF)**
2. **6 Dịch vụ Nghiệp vụ Đa ngôn ngữ (khởi động trước Gateway):**
   - `DichVuQuanLyNguoiDung` (C# .NET 8): HTTP `:5244` | gRPC `:6244` — PBKDF2-SHA256 + cấp JWT HS256
   - `DichVuQuanLyPhim` (Python FastAPI): HTTP `:5081` | gRPC `:6081` — Phim, Thể loại, Đánh giá 1–5 sao
   - `DichVuQuanLySuatChieu` (Python FastAPI): HTTP `:5053` | gRPC `:6053` — 5 Phòng chiếu, Suất chiếu & `SuatChieuGrpc`
   - `DichVuDatVe` (C# .NET 8): HTTP `:5086` | gRPC `:6086` — Đặt vé, Máy trạng thái, Vé QR & `DatVeGrpc`
   - `DichVuThongBao` (Node.js Express): HTTP `:5089` | gRPC `:6089` — Hộp thư thông báo & `ThongBaoGrpc`
   - `DichVuThanhToan` (Node.js Express): HTTP `:5087` | gRPC `:6087` — Thanh toán (Idempotency + Bounded Retry + gRPC Orchestration)
3. **API Gateway (`CongKetNoiAPI`, Port `5005`)**: REST-to-gRPC Transcoding, JWT RBAC/Anti-IDOR, Trace Log (`/api/gateway/traces`), OpenAPI Docs (`/docs`)
4. **2 Ứng dụng Web Tiêu thụ Dịch vụ:**
   - `GiaoDienKhachHang` (C# MVC, Port `5254`)
   - `GiaoDienQuanTri` (C# MVC, Port `5074`)

---

## 2. Dữ liệu ban đầu & Tài khoản mẫu

### Khởi tạo Cơ sở dữ liệu
Chạy lần lượt 2 tập lệnh trong SQL Server Management Studio hoặc `sqlcmd` (hoặc dùng `docker compose up` để `cinego-db-init` tự nạp):
1. [Tao_CSDL.sql](Tao_CSDL.sql) — Tạo 14 bảng chuẩn hóa 3NF/BCNF.
2. [CSDL_DatVeXemPhim_InsertData.sql](CSDL_DatVeXemPhim_InsertData.sql) — Nạp 8 tài khoản mẫu (PBKDF2), 16 phim, 5 phòng chiếu, 152 ghế, 30 suất chiếu, 952 ghế mở bán.

### Tài khoản mẫu (Đủ cả 3 vai trò)
| Vai trò | Email | Mật khẩu | Quyền hạn |
| :--- | :--- | :--- | :--- |
| `QuanTri` | `admin@cinego.vn` | `admin123` | Toàn quyền hệ thống, bao gồm Quản lý Người dùng & Phân quyền |
| `NhanVien` | `nhanvien@cinego.vn` | `123456` | Vận hành Phim, Suất chiếu, Quản lý Đặt vé, Hoàn tiền, Soát vé QR (bị chặn Quản lý User) |
| `KhachHang` | `buituananh@gmail.com` | `123456` | Đặt vé, thanh toán, chỉ xem lịch sử & vé QR của chính mình (chống IDOR) |
| `KhachHang` | `hoangngocanh@gmail.com` | `123456` | Tài khoản khách hàng thứ 2 phục vụ kiểm thử cô lập dữ liệu cá nhân |

---

## 3. Hướng dẫn chạy từ mã nguồn (Native Host Windows)

1. Sao chép tệp cấu hình mẫu `.env.example` thành `.env` (tùy chọn nếu thay đổi mật khẩu SQL).
2. Kiểm tra dịch vụ SQL Server đang bật (`ADMIN-PC` hoặc `127.0.0.1:1433`) và có đăng nhập `cinego_app` / `CineGo@2026!`.
3. Chạy lệnh biên dịch và khởi chạy đồng bộ theo đúng thứ tự:
   - Cách nhanh: nhấp đúp **[ChayHeThong.bat](ChayHeThong.bat)** (gọi [ChayHeThong.ps1](ChayHeThong.ps1)).
   - Để dừng toàn bộ tiến trình: chạy **[DungHeThong.bat](DungHeThong.bat)**.
4. Truy cập các địa chỉ:
   - Trang Khách hàng: http://localhost:5254
   - Trang Quản trị: http://localhost:5074
   - Tài liệu OpenAPI & gRPC: http://localhost:5005/docs
   - Health Check 6 dịch vụ gRPC: http://localhost:5005/api/gateway/health
   - Nhật ký truy vết Correlation ID: http://localhost:5005/api/gateway/traces

---

## 4. Hướng dẫn chạy bằng Docker Compose (11 Containers)
```powershell
docker compose up -d --build
```
Hoặc chạy file **[ChayDocker.bat](ChayDocker.bat)**.

---

## 5. Chạy bộ kiểm thử tích hợp tự động (18 Kịch bản)
Bộ kiểm thử tự động kiểm tra đầy đủ luồng chính, 4 tình huống đặc thù, hợp đồng dịch vụ, phối hợp & tái sử dụng, máy trạng thái, xác thực JWT/RBAC/IDOR, retry/idempotency, correlation-ID trace và giao diện Web:
```powershell
python tests\test_integration_soa_grpc.py
```
Kết quả chi tiết được xuất ra `tests/ket_qua_kiem_thu.json` và `tests/BAO_CAO_KIEM_THU.md`.

---

## 6. Hướng dẫn tái hiện 4 tình huống đặc thù & xử lý trạng thái chưa rõ

1. **Tình huống 1 — Yêu cầu đồng thời (Nhiều người tranh 1 ghế cuối):**
   - Trong `DichVuQuanLySuatChieu/app.py`, `SuatChieuGrpc.KiemTraVaGiuGhe` sử dụng giao dịch tường minh với khóa dòng SQL Server `WITH (UPDLOCK, ROWLOCK, HOLDLOCK)` và câu lệnh `UPDATE ... WHERE TrangThai = N'Trong'`.
   - Tái hiện tự động trong `TC-16` của `tests/test_integration_soa_grpc.py`: phóng đồng thời **5 luồng song song** đặt cùng 1 ghế trống cuối → chỉ **đúng 1 luồng** giữ được (`201`), **4 luồng còn lại** bị chặn sạch (`400 BusinessError`).
2. **Tình huống 2 — Yêu cầu lặp (`X-Idempotency-Key`):**
   - Gửi cùng `POST /api/thanhtoan/tao-giao-dich` 2 lần với header `X-Idempotency-Key: PAY-DEMO-1` → lần 2 trả ngay `HTTP 200` + header `X-Idempotency-Replayed: true`, không chèn thêm dòng `ThanhToan` và không gửi trùng thông báo (`TC-11`).
3. **Tình huống 3 — Lỗi giữa quy trình & Chậm phản hồi trạng thái chưa rõ:**
   - **Lỗi giữa quy trình:** Gọi `POST /api/thanhtoan/tao-giao-dich` kèm `X-Simulate-Fault: mid-process-fail` (hoặc gặp lỗi thật trong `DatVeService.TaoDonDatVeAsync`). Hệ thống tự động xử lý bù: `ThanhToan` chuyển `ThatBai` (`422 MidProcessCompensation`), đơn đặt vé không bị chốt khống, hoặc `DatVeService` tự gọi gRPC trả ghế về `Trong` (`TC-17`).
   - **Chậm phản hồi chưa rõ kết quả (`ChoXuLy` → Tra cứu & Đối soát):** Gọi thanh toán kèm `X-Simulate-Fault: slow-timeout-after-commit` (hoặc gặp `DEADLINE_EXCEEDED` thật). Giao dịch được lưu bền vững ở `ChoXuLy` (`HTTP 202 UncertainOutcome`). Người gọi **không gửi lại mù quáng** mà tra cứu qua `GET /api/thanhtoan/tra-cuu?maDatVe={id}`, sau đó gọi `POST /api/thanhtoan/doi-soat/{id}` để đối chiếu trạng thái thực tại `DichVuDatVe` (`TC-18`).
4. **Tình huống 4 — Hủy, gia hạn & hoàn tiền theo điều kiện trạng thái:**
   - Gia hạn giữ ghế (`POST /api/datve/{id}/gia-han`) +5 phút chỉ thành công khi đơn đang `ChoThanhToan`; nếu đơn đã `DaThanhToan`/`DaHuy` sẽ bị chặn `409 CANNOT_EXTEND_ORDER`.
   - Hủy đơn (`POST /api/datve/{id}/huy`) và Hoàn tiền (`POST /api/thanhtoan/{id}/hoan-tien`) gọi gRPC `SuatChieuGrpc` giải phóng ghế về `Trong`, đồng thời chặn hoàn tiền 2 lần (`409 PAYMENT_ALREADY_REFUNDED`).

---

## 7. Tập yêu cầu API & Bảng phân công thành viên
- Tập yêu cầu **Postman Collection v2.1**: [CineGo_SOA_gRPC.postman_collection.json](docs/CineGo_SOA_gRPC.postman_collection.json)
- Tập yêu cầu **REST Client (`.http`)**: [cinego_api_requests.http](docs/cinego_api_requests.http)
- **Bảng phân công, minh chứng đóng góp & tự đánh giá thành viên**: [Bang_Phan_Cong_Va_Tu_Danh_Gia.md](Bang_Phan_Cong_Va_Tu_Danh_Gia.md)

