# MINH CHỨNG YÊU CẦU 7: KIỂM THỬ TỰ ĐỘNG & BÁO CÁO KẾT QUẢ

## 1. Yêu cầu đối chiếu
- Có **ít nhất 10 tình huống** kiểm thử với đầy đủ: dữ liệu đầu vào, kết quả mong đợi và kết quả thực tế.
- Có **kiểm thử tích hợp tự động** bao phủ cả luồng chính lẫn các tình huống lỗi tiêu biểu.

## 2. Kết quả chạy thực tế bộ kiểm thử tích hợp tự động (`18/18 PASS`)
Kịch bản `test_integration_soa_grpc.py` tự động khởi chạy đồng thời toàn bộ 09 tiến trình thật (`C# .NET 8`, `Python FastAPI/gRPC`, `Node.js Express/gRPC`, `CongKetNoiAPI`, `GiaoDienKhachHang`, `GiaoDienQuanTri`) kết nối tới `SQL Server`, thực thi **18 tình huống kiểm thử** (`TC-01` → `TC-18`) và đạt **18/18 PASS** (lúc `2026-12-11 17:16:20`):

- **TC-01**: Health Check 6/6 dịch vụ gRPC HTTP/2 + OpenAPI 3.0.3 (`PASS`)
- **TC-02**: Từ chối sai mật khẩu (`401 AuthenticationError`) & cấp JWT HS256 cho `KhachHang`, `NhanVien`, `QuanTri` (`PASS`)
- **TC-03**: Chặn API đặt vé & quản trị khi thiếu Bearer JWT (`401`) (`PASS`)
- **TC-04**: Phân quyền RBAC tại Gateway (`KhachHang` 403, `NhanVien` xem đơn 200 nhưng bị chặn quản lý User 403, `QuanTri` 200) (`PASS`)
- **TC-05**: Chống IDOR khi Khách hàng B cố xem/thanh toán đơn của Khách hàng A (`403` trên cả 4 điểm truy cập) (`PASS`)
- **TC-06**: Quy tắc nghiệp vụ đầu vào (đặt >8 ghế, `giaVe < 0`, phương thức thanh toán sai → `400 BusinessError, retryable=false`) (`PASS`)
- **TC-07**: Luồng phối hợp 4 dịch vụ gRPC (C# → Python → Node.js → C# + Node.js) tạo đơn, giữ ghế, thanh toán, xuất QR & tăng thông báo (`PASS`)
- **TC-08**: Chặn đặt trùng ghế đã thanh toán/đang giữ (`400 BusinessError`) (`PASS`)
- **TC-09**: Máy trạng thái đơn vé (chặn xuất QR khi `ChoThanhToan`, chặn chuyển ngược `DaThanhToan -> ChoThanhToan` và `DaHuy -> DaThanhToan` → `409 INVALID_STATE_TRANSITION`) (`PASS`)
- **TC-10**: Soát vé QR check-in lần 1 `DaSuDung`, quét lại lần 2 bị từ chối (`PASS`)
- **TC-11**: Chống xử lý trùng bằng `X-Idempotency-Key` (`X-Idempotency-Replayed: true`, không nhân đôi giao dịch/thông báo) (`PASS`)
- **TC-12**: Tái sử dụng dịch vụ khi Hoàn tiền giải phóng ghế & chặn hoàn tiền trùng lần 2 (`409 PAYMENT_ALREADY_REFUNDED`) (`PASS`)
- **TC-13**: Tắt tạm thời `DichVuQuanLySuatChieu` kiểm chứng Retry có điều kiện (`GET` retry `attempts=3` → `503 ConnectionError`, `POST` không `Idempotency-Key` không retry `attempts=1` → `503`) và tự phục hồi (`PASS`)
- **TC-14**: Truy vết chuỗi xử lý theo `CorrelationId` qua `/api/gateway/traces/{cid}` (`PASS`)
- **TC-15**: Kiểm thử giao diện Web MVC thật giữ JWT Session (`:5254` chọn ghế/lịch sử; `:5074` từ chối `KhachHang` & kiểm soát RBAC `NhanVien`) (`PASS`)
- **TC-16**: **Yêu cầu đồng thời**: 5 luồng đặt song song cùng 1 ghế cuối (`UPDLOCK, ROWLOCK, HOLDLOCK`) → đúng 1 thắng (`201`), 4 thua (`400 BusinessError`) (`PASS`)
- **TC-17**: **Gia hạn giữ ghế & Lỗi giữa quy trình**: gia hạn khi `ChoThanhToan` (`200`), lỗi giữa quy trình tự động xử lý bù `ThanhToan -> ThatBai` (`422`), đơn giữ an toàn (`PASS`)
- **TC-18**: **Chậm phản hồi & Đối soát trạng thái chưa rõ**: trả `202 ChoXuLy` → `tra-cuu` xác nhận `ChoXuLy` → `doi-soat` đồng bộ `ThanhCong` + lấy QR không trừ trùng; chặn gia hạn sau TT `409` (`PASS`)

## 3. Hiện vật đính kèm
- `BAO_CAO_KIEM_THU.md` (bảng tổng hợp 15 kịch bản đầy đủ Đầu vào / Kỳ vọng / Thực tế / PASS)
- `ket_qua_kiem_thu.json` (dữ liệu kết quả xuất trực tiếp từ lần chạy thực tế)
- `test_integration_soa_grpc.py` (mã nguồn kịch bản kiểm thử tích hợp tự động — chạy bằng `python tests\test_integration_soa_grpc.py`).
