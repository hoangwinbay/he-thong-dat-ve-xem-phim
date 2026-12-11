# MINH CHỨNG YÊU CẦU 4: XÁC THỰC VÀ PHÂN QUYỀN

## 1. Yêu cầu đối chiếu
- Có ít nhất **2 vai trò** (Hệ thống triển khai đầy đủ **3 vai trò**: `KhachHang`, `NhanVien`, `QuanTri`).
- **Kiểm tra quyền ngay tại API cần bảo vệ** (không chỉ ẩn nút hay chặn trên giao diện Web).
- **Kiểm thử thao tác không được phép và truy cập dữ liệu ngoài phạm vi được cấp** (chống IDOR).

## 2. Cơ chế cài đặt đa lớp
1. **Cấp JWT Bearer Token chuẩn HS256 tại `DichVuQuanLyNguoiDung`:**
   - `JwtTokenHelper.cs` sinh JWT gồm `userId`, `email`, `role`, thời hạn 8 giờ khi đăng nhập/đăng ký thành công sau khi kiểm chứng mật khẩu băm `PBKDF2-HMAC-SHA256` (100.000 vòng, Salt 16B).
2. **Xác thực JWT, Kiểm tra quyền RBAC & Chống IDOR ngay tại API Gateway (`CongKetNoiAPI`):**
   - `JwtValidator.cs` xác minh chữ ký HMAC-SHA256 và thời hạn JWT.
   - `ReverseProxyController.cs` kiểm tra quyền trên mọi tuyến API bảo vệ:
     - Thiếu hoặc sai JWT → `401 Unauthorized` (`AuthenticationError`).
     - `KhachHang` gọi API quản trị (`/api/datve` danh sách toàn rạp, `POST/PUT/DELETE /api/phim`, `/api/suatchieu`, `/api/thanhtoan/{id}/hoan-tien`, `/api/vedientu/soat-ve`) → `403 Forbidden` (`AuthorizationError`).
     - `NhanVien` xem/xử lý được đơn đặt vé và soát QR, nhưng gọi quản trị người dùng (`GET /api/nguoidung`, `phan-quyen`, `DELETE /api/nguoidung/{id}`) → bị chặn `403 Forbidden` (chỉ `QuanTri` được phép).
     - **Chống truy cập ngoài phạm vi (Anti-IDOR):** Khi `KhachHang` gọi tới `/api/datve/{id}`, `/api/datve/nguoidung/{uid}`, `/api/thanhtoan/tao-giao-dich`, `/api/thongbao/nguoidung/{uid}`, `/api/aggregation/datve/{id}`, Gateway gọi trực tiếp gRPC `DatVeGrpc.LayDonChoThanhToan` đối chiếu `MaNguoiDung == token.UserId`; nếu khác chủ sở hữu → chặn ngay với `HTTP 403 Forbidden`.
3. **Bảo vệ ở tầng Giao diện MVC:** `AdminRoleAuthFilter.cs` chặn khách chưa đăng nhập và từ chối hoàn toàn tài khoản `KhachHang` trên cổng Quản trị `:5074`.

## 3. Kết quả kiểm chứng tự động (`TC-02`, `TC-03`, `TC-04`, `TC-05`, `TC-15`)
- **`TC-03` PASS:** Gọi `POST /api/datve` và `GET /api/nguoidung` không có JWT → `HTTP 401 AuthenticationError`.
- **`TC-04` PASS:** `KhachHang` gọi `GET /api/datve` (`403`), `POST /api/phim` (`403`); `NhanVien` gọi `GET /api/nguoidung` (`403`) nhưng gọi `GET /api/datve` (`200`); `QuanTri` gọi `GET /api/nguoidung` (`200`).
- **`TC-05` PASS:** `KhachHang #5` truy cập đơn `#15` & lịch sử của `KhachHang #4` qua 4 endpoint (`GET /api/datve/15`, `GET /api/datve/nguoidung/4`, `POST /api/thanhtoan/tao-giao-dich`, `GET /api/aggregation/datve/15`) → **tất cả trả `HTTP 403 Forbidden`**.
- **`TC-15` PASS:** Cổng Quản trị MVC `:5074` từ chối tài khoản `KhachHang`, cho phép `NhanVien` vào `/QuanLyDatVe` (`200`) và chặn `/QuanLyNguoiDung` (`302`).

## 4. Hiện vật đính kèm
- `JwtTokenHelper.cs`, `JwtValidator.cs`, `ReverseProxyController.cs`, `AdminRoleAuthFilter.cs`, `ch2_usecase_rbac.png`.
