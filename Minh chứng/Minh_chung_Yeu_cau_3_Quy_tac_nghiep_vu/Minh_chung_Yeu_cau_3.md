# MINH CHỨNG YÊU CẦU 3: QUY TẮC NGHIỆP VỤ & MÁY TRẠNG THÁI

## 1. Yêu cầu đối chiếu
- Kiểm tra dữ liệu và điều kiện thực hiện **tại phía dịch vụ** (Service layer, không chỉ phụ thuộc kiểm tra phía giao diện).
- Kiểm soát chặt chẽ việc **chuyển trạng thái theo đúng quy trình** (State Machine).

## 2. Các quy tắc nghiệp vụ đã cài đặt tại phía dịch vụ
1. **Kiểm tra dữ liệu & điều kiện đặt vé tại `DichVuDatVe` (`DatVeService.cs`):**
   - Bắt buộc `MaNguoiDung > 0`, `MaSuatChieu > 0`, chọn từ `1` đến tối đa `8` ghế/đơn (`MAX_SEATS_EXCEEDED`), không trùng mã ghế trong yêu cầu (`DUPLICATE_SEATS_IN_REQUEST`).
   - Kiểm tra tranh chấp ghế thời gian thực tại Python `DichVuQuanLySuatChieu` (`KiemTraVaGiuGhe`): từ chối với `HTTP 400 BusinessError` nếu ghế đang ở trạng thái `DangGiu` còn hạn hoặc `DaDat`.
2. **Máy trạng thái đơn đặt vé tại `DichVuDatVe` (`DatVeService.cs`):**
   - Ma trận chuyển trạng thái hợp lệ (`AllowedTransitions`):
     - `ChoThanhToan` ➔ `DaThanhToan` | `DaHuy` | `HetHan`
     - `DaThanhToan` ➔ `DaHuy`
     - `DaHuy` và `HetHan` là **trạng thái kết thúc (Terminal States)**: không thể chuyển sang bất kỳ trạng thái nào khác.
   - Mọi yêu cầu chuyển trạng thái sai quy trình (ví dụ `DaThanhToan -> ChoThanhToan` hoặc `DaHuy -> DaThanhToan`) đều bị dịch vụ ném `BusinessRuleException(409, "INVALID_STATE_TRANSITION", ...)`.
   - Ràng buộc phát hành vé QR: `PhatHanhVeChoDonDatVeAsync` chặn xuất mã QR nếu đơn chưa ở trạng thái `DaThanhToan` (`409 ORDER_NOT_PAID`).
   - Ràng buộc soát vé QR: Chặn vé `DaHuy` hoặc vé đã `DaSuDung` (trả thông báo chi tiết giờ đã soát trước đó).
3. **Kiểm tra dữ liệu tại `DichVuQuanLySuatChieu` & `DichVuThanhToan`:**
   - Suất chiếu yêu cầu `maPhim > 0`, `maPhong > 0`, `giaVe > 0` (`INVALID_SHOWTIME_DATA`).
   - Thanh toán chỉ chấp nhận phương thức trong danh sách (`VNPAY`, `MoMo`, `ZaloPay`, `ChuyenKhoan`, `TienMatTaiRap`), `soTien > 0`, chặn thanh toán đơn `DaThanhToan`/`DaHuy`/`HetHan` (`409`) và **chặn hoàn tiền trùng lặp lần 2** (`409 PAYMENT_ALREADY_REFUNDED`).

## 3. Kết quả kiểm chứng tự động (`TC-06`, `TC-08`, `TC-09`, `TC-10`)
- **`TC-06` PASS:** Đặt 9 ghế → `400 MAX_SEATS_EXCEEDED`; tạo suất `giaVe=-5000` → `400`; thanh toán `BITCOIN_FAKE` → `400 BusinessError`.
- **`TC-08` PASS:** Đặt trùng ghế đã bán `#37` (`E5`) → `400 Các ghế sau đã được người khác giữ hoặc đặt: E5`.
- **`TC-09` PASS:** Xuất QR khi mới `ChoThanhToan` → `409`; chuyển ngược `DaThanhToan -> ChoThanhToan` → `409`; ép `DaHuy -> DaThanhToan` → `409 INVALID_STATE_TRANSITION`.
- **`TC-10` PASS:** Quét QR lần 1 → `hopLe=true (DaSuDung)`; quét lại lần 2 → `hopLe=false (Vé đã được soát...)`.

## 4. Hiện vật mã nguồn đính kèm
- `DatVeService.cs`
- `BusinessRuleException.cs`
