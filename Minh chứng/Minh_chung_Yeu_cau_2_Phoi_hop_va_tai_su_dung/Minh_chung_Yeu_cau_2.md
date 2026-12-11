# MINH CHỨNG YÊU CẦU 2: PHỐI HỢP VÀ TÁI SỬ DỤNG

## 1. Yêu cầu đối chiếu
- Trình diễn **một quy trình qua cả ≥ 3 dịch vụ**.
- Trình diễn **hai quy trình sử dụng chung một dịch vụ**.
- Thể hiện trực quan trên **sơ đồ tương tác**.

## 2. Minh chứng 1: Một quy trình phối hợp qua 4 dịch vụ đa ngôn ngữ (C# ↔ Python ↔ Node.js)
Quy trình **Đặt vé, Giữ ghế, Thanh toán, Xuất vé QR & Gửi thông báo** đi xuyên qua **04 dịch vụ độc lập** bằng gRPC HTTP/2:
1. **`DichVuDatVe` (C# .NET 8 — gRPC `:6086`)**: Tiếp nhận yêu cầu đặt vé, tạo đơn `ChoThanhToan`.
2. **`DichVuQuanLySuatChieu` (Python FastAPI/grpc.aio — gRPC `:6053`)**: `DichVuDatVe` gọi gRPC `SuatChieuGrpc.KiemTraVaGiuGhe` sang Python để kiểm tra ghế trống, giải phóng ghế quá hạn và khóa ghế `DangGiu` trong 10 phút.
3. **`DichVuThanhToan` (Node.js `@grpc/grpc-js` — gRPC `:6087`)**: Nhận lệnh thanh toán → gọi gRPC `DatVeGrpc.LayDonChoThanhToan` sang C# kiểm chứng đơn → ghi biên lai `ThanhCong` → gọi gRPC `DatVeGrpc.XacNhanThanhToanVaPhatHanhVe` sang C# (`:6086`) → C# gọi tiếp gRPC `SuatChieuGrpc.CapNhatTrangThaiGhe('DaDat')` sang Python (`:6053`) chốt cứng ghế và phát hành mã QR `CINEGO-...`.
4. **`DichVuThongBao` (Node.js `@grpc/grpc-js` — gRPC `:6089`)**: `DichVuThanhToan` gọi tiếp gRPC `ThongBaoGrpc.GuiThongBaoNoiBo` để tự động gửi thông báo xác nhận vé QR vào hộp thư khách hàng.

**Kết quả chạy thực tế (`TC-07`):** Tạo đơn `#15`, giao dịch `#11`, tự động sinh mã QR `CINEGO-15-29-E5-DF9670` và số thông báo chưa đọc của khách hàng `#4` tăng `3 -> 4`.

## 3. Minh chứng 2: Hai quy trình tái sử dụng chung dịch vụ cốt lõi
- **Quy trình 1 (Đặt vé trực tuyến của Khách hàng):** Sử dụng `DichVuDatVe` (`:6086`) và `DichVuQuanLySuatChieu` (`SuatChieuGrpc.KiemTraVaGiuGhe`, `CapNhatTrangThaiGhe('DaDat')`).
- **Quy trình 2 (Hoàn tiền & Hủy vé của Nhân viên rạp):** Từ `DichVuThanhToan` (Node.js) **tái sử dụng** chính `DichVuDatVe` qua hàm `DatVeGrpc.HuyDonKhiHoanTien` và `DichVuQuanLySuatChieu` qua hàm `SuatChieuGrpc.CapNhatTrangThaiGhe('Trong')` để hủy vé QR và mở bán lại ghế ngay lập tức.

**Kết quả chạy thực tế (`TC-12`):** Hoàn tiền GD `#11` (`HTTP 200`), ngay sau đó khách hàng `#5` đặt lại thành công đúng ghế `#37` vừa được giải phóng (`HTTP 201`).

## 4. Hiện vật sơ đồ trong thư mục này
- `ch2_reuse_orchestration.png`: Sơ đồ phối hợp 4 dịch vụ gRPC & Tái sử dụng 2 dịch vụ dùng chung.
- `ch2_sequence_polyglot.png`: Biểu đồ tuần tự 17 bước giao tiếp gRPC đa ngôn ngữ.
- `ch2_interservice_communication.png`: Sơ đồ kiến trúc giao tiếp gRPC Bắc–Nam & Đông–Tây.
