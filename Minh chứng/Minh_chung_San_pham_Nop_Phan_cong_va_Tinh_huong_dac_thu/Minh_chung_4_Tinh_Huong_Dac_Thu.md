# MINH CHỨNG 4 TÌNH HUỐNG ĐẶC THÙ, XỬ LÝ TRẠNG THÁI CHƯA RÕ & 5 SẢN PHẨM NỘP

## 1. Đối chiếu giải quyết 4 tình huống đặc thù & xử lý chậm phản hồi

| Tình huống đặc thù | Cơ chế cài đặt trong mã nguồn | Kết quả kiểm chứng tự động (`18/18 PASS`) |
| :--- | :--- | :--- |
| **1. Yêu cầu đồng thời** *(tranh 1 ghế cuối)* | `DichVuQuanLySuatChieu/app.py`: Transaction cô lập + khóa bi quan mức dòng SQL Server **`WITH (UPDLOCK, ROWLOCK, HOLDLOCK)`** + cập nhật nguyên tử có điều kiện `WHERE TrangThai = N'Trong'` kiểm tra `cur.rowcount == len(seat_ids)`. | **`TC-16` PASS:** 5 luồng đặt song song cùng tranh 1 ghế cuối → đúng **1 luồng thắng (`201`)**, **4 luồng thua (`400 BusinessError`)**, không trùng ghế. |
| **2. Yêu cầu lặp** *(chống tạo đơn/thu tiền/thông báo trùng)* | `IdempotencyStore.cs` tại Gateway (TTL 15p) + `idempotencyCache` tại `DichVuThanhToan/server.js` theo header **`X-Idempotency-Key`**. | **`TC-11` PASS:** Gửi lại `POST /api/thanhtoan/tao-giao-dich` cùng key → trả `200` + `X-Idempotency-Replayed: true`, không nhân đôi GD hay thông báo. |
| **3. Lỗi giữa quy trình & Xử lý bù** | • `DatVeService.cs`: lỗi lưu đơn sau khi giữ ghế Python → tự gọi gRPC bù `CapNhatTrangThaiGhe('Trong')`.<br>• `DichVuThanhToan/server.js`: khởi tạo `ThanhToan = 'ChoXuLy'`; nếu bước xác nhận vé lỗi giữa quy trình → bù `ThanhToan -> 'ThatBai'` (`422 MidProcessCompensation`), không sinh vé ma. | **`TC-17` PASS:** `X-Simulate-Fault: mid-process-fail` → trả `422 compensated=true`, `ThanhToan=ThatBai`, đơn vé vẫn an toàn ở `ChoThanhToan`. |
| **4. Hủy / Gia hạn / Hoàn tiền theo trạng thái** | • `POST /api/datve/{id}/gia-han`: chỉ hợp lệ khi `ChoThanhToan` (+5p); chặn `409 CANNOT_EXTEND_ORDER` sau khi `DaThanhToan`.<br>• Hủy đơn & Hoàn tiền (chặn hoàn trùng `409 PAYMENT_ALREADY_REFUNDED`) gọi gRPC trả ghế về `Trong`. | **`TC-09`, `TC-12`, `TC-17`, `TC-18` PASS:** Gia hạn khi `ChoThanhToan` (`200`), chặn gia hạn sau TT (`409`), hoàn tiền giải phóng ghế đặt lại được (`201`). |
| **5. Chậm phản hồi & Trạng thái chưa rõ** | Chậm phản hồi không kết luận chưa thực hiện: giữ `ThanhToan` ở **`ChoXuLy`** (`202 UncertainOutcome`), cung cấp **`GET /api/thanhtoan/tra-cuu`** & **`POST /api/thanhtoan/doi-soat/{maDatVe}`** đối chiếu trạng thái thật từ `DichVuDatVe` (`ThanhCong` + QR không trừ trùng, hoặc bù `ThatBai`). | **`TC-18` PASS:** `slow-timeout-after-commit` → `202 ChoXuLy` → `tra-cuu` ra `ChoXuLy` → `doi-soat` trả `CONFIRMED_FROM_DOWNSTREAM_TRUTH` (`ThanhCong` + QR). |

## 2. Hiện vật đủ 5 sản phẩm nộp trong thư mục & dự án
1. **Mã nguồn & Cấu hình mẫu:** Toàn bộ 6 dịch vụ đa ngôn ngữ + Gateway + 2 Web MVC + `.env.example` + `docker-compose.yml`.
2. **Báo cáo đầy đủ:** [BaoCao_HeThong_DatVeXemPhim_SOA_gRPC_DayDu.docx](file:///d:/He_Thong_Dat_Ve_Xem_Phim/BaoCao_HeThong_DatVeXemPhim_SOA_gRPC_DayDu.docx).
3. **Dữ liệu ban đầu, tài khoản mẫu, tập yêu cầu API & kiểm thử tự động:** `Tao_CSDL.sql`, `CSDL_DatVeXemPhim_InsertData.sql`, `CineGo_SOA_gRPC.postman_collection.json`, `cinego_api_requests.http`, `tests/test_integration_soa_grpc.py` (`18/18 PASS`).
4. **Hướng dẫn cài đặt, khởi động & tái hiện tình huống đặc thù:** `README.md` (Mục 1–7).
5. **Bảng phân công, minh chứng đóng góp & tự đánh giá:** `Bang_Phan_Cong_Va_Tu_Danh_Gia.md`.
