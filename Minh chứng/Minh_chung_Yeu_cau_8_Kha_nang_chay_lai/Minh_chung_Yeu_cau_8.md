# MINH CHỨNG YÊU CẦU 8: KHẢ NĂNG CHẠY LẠI

## 1. Yêu cầu đối chiếu
- Cung cấp **cấu hình mẫu** (`.env.example`, `docker-compose.yml`).
- Cung cấp **dữ liệu ban đầu** (`Tao_CSDL.sql`, `CSDL_DatVeXemPhim_InsertData.sql`, `docker/init_db.py`).
- Cung cấp **tài khoản mẫu** cho đầy đủ các vai trò.
- Cung cấp **thứ tự khởi động** và **hướng dẫn chạy chi tiết từ mã nguồn** (`README.md`, `ChayHeThong.ps1`).

## 2. Tóm tắt hướng dẫn chạy lại nhanh
1. **Cấu hình mẫu:** Sao chép `.env.example` thành `.env` (chứa `SA_PASSWORD`, `APP_DB_PASSWORD`, `JWT_SECRET`, `SQL_SERVER`, `SQL_DATABASE`, `SQL_USER`, `SQL_PASSWORD`, `ODBC_DRIVER`).
2. **Dữ liệu ban đầu:** Chạy `Tao_CSDL.sql` (tạo 14 bảng chuẩn hóa 3NF/BCNF) và `CSDL_DatVeXemPhim_InsertData.sql` (nạp 8 người dùng PBKDF2, 16 phim, 5 phòng chiếu, 152 ghế, 30 suất chiếu, 952 ghế-suất), hoặc dùng `docker compose up -d --build` để container `cinego-db-init` tự nạp tự động.
3. **Tài khoản mẫu (3 vai trò):**
   - `QuanTri`: `admin@cinego.vn` / `admin123`
   - `NhanVien`: `nhanvien@cinego.vn` / `123456`
   - `KhachHang`: `buituananh@gmail.com` / `123456` (và `hoangngocanh@gmail.com` / `123456`)
4. **Thứ tự khởi động chuẩn (trong `ChayHeThong.ps1` & `docker-compose.yml`):**
   - Bước 1: SQL Server (`1433` hoặc `14330` trong Docker)
   - Bước 2: 6 Dịch vụ gRPC đa ngôn ngữ (`DichVuQuanLyNguoiDung` `:6244`, `DichVuQuanLyPhim` `:6081`, `DichVuQuanLySuatChieu` `:6053`, `DichVuDatVe` `:6086`, `DichVuThongBao` `:6089`, `DichVuThanhToan` `:6087`)
   - Bước 3: `CongKetNoiAPI` (`:5005`)
   - Bước 4: `GiaoDienQuanTri` (`:5074`) & `GiaoDienKhachHang` (`:5254`).

## 3. Hiện vật đính kèm
- `README.md` (hướng dẫn chạy chi tiết từ mã nguồn, Docker & chạy test)
- `.env.example` (tệp biến môi trường mẫu)
- `docker-compose.yml` (cấu hình chạy trọn bộ 11 containers)
- `ChayHeThong.ps1` (kịch bản tự động biên dịch và khởi chạy đúng thứ tự 9 tiến trình)
- `ch3_docker_deployment.png` (sơ đồ triển khai Container Docker Compose).
