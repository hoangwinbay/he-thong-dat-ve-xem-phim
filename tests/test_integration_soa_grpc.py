# -*- coding: utf-8 -*-
"""
Bộ kiểm thử tích hợp tự động toàn diện (15 kịch bản) cho hệ thống Rạp Chiếu Phim CineGo (Polyglot SOA + gRPC).
Kiểm chứng đầy đủ 8 tiêu chí:
1. Hợp đồng dịch vụ (.proto + OpenAPI 3.0.3)
2. Phối hợp 3+ dịch vụ & Tái sử dụng dịch vụ dùng chung
3. Quy tắc nghiệp vụ & Máy trạng thái đơn vé
4. Xác thực JWT, Phân quyền RBAC >= 2 vai trò & Chống truy cập dữ liệu ngoài phạm vi (IDOR)
5. Gọi dịch vụ, Timeout, Bounded Conditional Retry & Phân biệt BusinessError vs ConnectionError
6. Trạng thái & Nhật ký truy vết Correlation ID / Business ID
7. Kiểm thử tự động >= 10 tình huống (có dữ liệu vào, kỳ vọng, kết quả thực tế)
8. Khả năng chạy lại & Giao diện Web Khách hàng / Quản trị
"""

import html
import json
import os
import subprocess
import sys
import time
import uuid
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime
import httpx

sys.stdout.reconfigure(encoding="utf-8")

ROOT = r"d:\He_Thong_Dat_Ve_Xem_Phim"
PY_EXE = sys.executable
GW = "http://127.0.0.1:5005"

SERVICES = [
    ("DichVuQuanLyNguoiDung", ["dotnet", "run", "--no-build"], os.path.join(ROOT, "DichVuQuanLyNguoiDung"), "http://127.0.0.1:5244/"),
    ("DichVuQuanLyPhim", [PY_EXE, "app.py"], os.path.join(ROOT, "DichVuQuanLyPhim"), "http://127.0.0.1:5081/"),
    ("DichVuQuanLySuatChieu", [PY_EXE, "app.py"], os.path.join(ROOT, "DichVuQuanLySuatChieu"), "http://127.0.0.1:5053/"),
    ("DichVuDatVe", ["dotnet", "run", "--no-build"], os.path.join(ROOT, "DichVuDatVe"), "http://127.0.0.1:5086/"),
    ("DichVuThongBao", ["node", "server.js"], os.path.join(ROOT, "DichVuThongBao"), "http://127.0.0.1:5089/"),
    ("DichVuThanhToan", ["node", "server.js"], os.path.join(ROOT, "DichVuThanhToan"), "http://127.0.0.1:5087/"),
    ("CongKetNoiAPI", ["dotnet", "run", "--no-build", "--urls", "http://127.0.0.1:5005"], os.path.join(ROOT, "CongKetNoiAPI"), "http://127.0.0.1:5005/api/gateway/services"),
    ("GiaoDienKhachHang", ["dotnet", "run", "--no-build", "--urls", "http://127.0.0.1:5254"], os.path.join(ROOT, "GiaoDienKhachHang"), "http://127.0.0.1:5254/"),
    ("GiaoDienQuanTri", ["dotnet", "run", "--no-build", "--urls", "http://127.0.0.1:5074"], os.path.join(ROOT, "GiaoDienQuanTri"), "http://127.0.0.1:5074/TaiKhoan/DangNhap"),
]

procs: dict[str, subprocess.Popen] = {}
results = []


def wait_ready(url: str, timeout: float = 25.0) -> bool:
    deadline = time.time() + timeout
    while time.time() < deadline:
        try:
            r = httpx.get(url, timeout=2.5, follow_redirects=True)
            if r.status_code < 500:
                return True
        except Exception:
            pass
        time.sleep(0.4)
    return False


def start_service(name: str):
    for s_name, cmd, cwd, probe in SERVICES:
        if s_name == name:
            p = subprocess.Popen(
                cmd,
                cwd=cwd,
                stdout=subprocess.PIPE,
                stderr=subprocess.STDOUT,
                text=True,
                encoding="utf-8",
                errors="replace",
            )
            procs[name] = p
            if not wait_ready(probe):
                raise RuntimeError(f"Service {name} failed to become ready at {probe}")
            return


def stop_service(name: str):
    p = procs.pop(name, None)
    if p is not None:
        try:
            if os.name == "nt":
                subprocess.run(["taskkill", "/F", "/T", "/PID", str(p.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=False)
            else:
                p.terminate()
                p.wait(timeout=4)
        except Exception:
            try:
                p.kill()
            except Exception:
                pass


def record_case(tc_id: str, category: str, title: str, input_data: str, expected: str, actual: str, passed: bool):
    results.append({
        "tcId": tc_id,
        "category": category,
        "title": title,
        "input": input_data,
        "expected": expected,
        "actual": actual,
        "status": "PASS" if passed else "FAIL",
    })
    print(f"  [{'PASS' if passed else 'FAIL'}] {tc_id} - {title}: {actual}")
    if not passed:
        raise AssertionError(f"{tc_id} FAILED! Expected: {expected} | Actual: {actual}")


def login_jwt(email: str, password: str) -> tuple[int, str, dict]:
    r = httpx.post(f"{GW}/api/nguoidung/dang-nhap", json={"email": email, "matKhau": password}, timeout=10)
    data = r.json() if r.text else {}
    return r.status_code, data.get("token", ""), data


def auth_headers(token: str, cid: str | None = None, idem: str | None = None) -> dict[str, str]:
    h = {"Authorization": f"Bearer {token}"}
    if cid:
        h["X-Correlation-Id"] = cid
    if idem:
        h["X-Idempotency-Key"] = idem
    return h


def main():
    os.makedirs(os.path.join(ROOT, "tests"), exist_ok=True)
    created_orders_cleanup: list[tuple[int, str]] = []
    print("=== KHOI CHAY HE THONG CINEGO POLYGLOT SOA + gRPC (9 TIEN TRINH) ===")
    try:
        for name, _, _, _ in SERVICES:
            start_service(name)
            print(f"  [READY] {name}")
        time.sleep(1.0)

        # ------------------------------------------------------------------
        # TC-01: Health Check 6/6 dịch vụ gRPC + Tài liệu OpenAPI 3.0.3
        # ------------------------------------------------------------------
        r_health = httpx.get(f"{GW}/api/gateway/health", timeout=10)
        h_json = r_health.json()
        r_openapi = httpx.get(f"{GW}/api/gateway/openapi.yaml", timeout=10)
        r_docs = httpx.get(f"{GW}/docs.html", timeout=10)
        ok_01 = (
            r_health.status_code == 200
            and h_json.get("healthyServices") == 6
            and r_openapi.status_code == 200
            and "openapi: 3.0.3" in r_openapi.text
            and r_docs.status_code == 200
        )
        record_case(
            "TC-01",
            "Hợp đồng dịch vụ & Health",
            "Kiểm tra 6/6 dịch vụ gRPC HTTP/2 và tài liệu OpenAPI 3.0.3",
            "GET /api/gateway/health, /api/gateway/openapi.yaml, /docs.html",
            "6/6 dịch vụ gRPC Healthy + OpenAPI 3.0.3 YAML (200 OK)",
            f"Healthy={h_json.get('healthyServices')}/6, OpenAPI={r_openapi.status_code}, Docs={r_docs.status_code}",
            ok_01,
        )

        # ------------------------------------------------------------------
        # TC-02: Xác thực PBKDF2 & Cấp JWT Token cho 3 vai trò
        # ------------------------------------------------------------------
        st_bad, tok_bad, body_bad = login_jwt("buituananh@gmail.com", "sai_mat_khau")
        st_kh1, tok_kh1, d_kh1 = login_jwt("buituananh@gmail.com", "123456")
        st_kh2, tok_kh2, d_kh2 = login_jwt("hoangngocanh@gmail.com", "123456")
        st_nv, tok_nv, d_nv = login_jwt("nhanvien@cinego.vn", "123456")
        st_ad, tok_ad, d_ad = login_jwt("admin@cinego.vn", "admin123")

        kh1_id = d_kh1["data"]["maNguoiDung"]
        kh2_id = d_kh2["data"]["maNguoiDung"]
        ok_02 = (
            st_bad == 401
            and body_bad.get("errorType") == "AuthenticationError"
            and st_kh1 == 200 and len(tok_kh1.split(".")) == 3
            and st_kh2 == 200 and len(tok_kh2.split(".")) == 3
            and st_nv == 200 and d_nv["data"]["vaiTro"] == "NhanVien"
            and st_ad == 200 and d_ad["data"]["vaiTro"] == "QuanTri"
        )
        record_case(
            "TC-02",
            "Xác thực & Cấp JWT",
            "Từ chối sai mật khẩu & cấp JWT HS256 cho KhachHang, NhanVien, QuanTri",
            "POST /api/nguoidung/dang-nhap (sai mật khẩu + 4 tài khoản 3 vai trò)",
            "Sai mật khẩu -> 401 AuthenticationError; 4 tài khoản hợp lệ -> 200 + JWT 3 phần",
            f"Bad={st_bad}({body_bad.get('errorType')}), KH1=#{kh1_id}, KH2=#{kh2_id}, NV=200, AD=200",
            ok_02,
        )

        # ------------------------------------------------------------------
        # TC-03: Chặn truy cập API bảo vệ khi thiếu JWT Token
        # ------------------------------------------------------------------
        r_no_jwt_1 = httpx.post(f"{GW}/api/datve", json={"maNguoiDung": kh1_id, "maSuatChieu": 1, "danhSachMaGheSuatChieu": [1]}, timeout=8)
        r_no_jwt_2 = httpx.get(f"{GW}/api/nguoidung", timeout=8)
        ok_03 = (
            r_no_jwt_1.status_code == 401
            and r_no_jwt_1.json().get("errorType") == "AuthenticationError"
            and r_no_jwt_2.status_code == 401
        )
        record_case(
            "TC-03",
            "Xác thực API Gateway",
            "Từ chối API đặt vé & quản trị khi không có Authorization Bearer JWT",
            "POST /api/datve & GET /api/nguoidung (không kèm Token)",
            "HTTP 401 Unauthorized (errorType=AuthenticationError)",
            f"/api/datve->{r_no_jwt_1.status_code}, /api/nguoidung->{r_no_jwt_2.status_code}",
            ok_03,
        )

        # ------------------------------------------------------------------
        # TC-04: Phân quyền RBAC ở mức API Gateway (KhachHang vs NhanVien vs QuanTri)
        # ------------------------------------------------------------------
        r_kh_all_orders = httpx.get(f"{GW}/api/datve", headers=auth_headers(tok_kh1), timeout=8)
        r_kh_add_movie = httpx.post(f"{GW}/api/phim", headers=auth_headers(tok_kh1), json={"tenPhim": "Hack"}, timeout=8)
        r_nv_users = httpx.get(f"{GW}/api/nguoidung", headers=auth_headers(tok_nv), timeout=8)
        r_nv_orders = httpx.get(f"{GW}/api/datve", headers=auth_headers(tok_nv), timeout=8)
        r_ad_users = httpx.get(f"{GW}/api/nguoidung", headers=auth_headers(tok_ad), timeout=8)
        ok_04 = (
            r_kh_all_orders.status_code == 403
            and r_kh_add_movie.status_code == 403
            and r_nv_users.status_code == 403
            and r_nv_orders.status_code == 200
            and r_ad_users.status_code == 200
        )
        record_case(
            "TC-04",
            "Phân quyền RBAC",
            "Kiểm soát quyền theo vai trò tại Gateway cho cả KhachHang, NhanVien, QuanTri",
            "KH gọi GET /api/datve & POST /api/phim; NV gọi GET /api/nguoidung & /api/datve; Admin gọi /api/nguoidung",
            "KH bị chặn 403; NV xem được đơn vé (200) nhưng bị chặn quản lý User (403); QuanTri (200)",
            f"KH->datve:{r_kh_all_orders.status_code}, KH->phim:{r_kh_add_movie.status_code}, NV->users:{r_nv_users.status_code}, NV->datve:{r_nv_orders.status_code}, AD->users:{r_ad_users.status_code}",
            ok_04,
        )

        # Chuẩn bị suất chiếu và 3 ghế trống để test
        suats = httpx.get(f"{GW}/api/suatchieu?trangThai=DangMoBan", timeout=10).json()
        chosen_suat = None
        free_seats = []
        for sc in suats:
            sodo = httpx.get(f"{GW}/api/ghe/suat-chieu/{sc['maSuatChieu']}", timeout=10).json()
            avail = [g for g in sodo.get("danhSachGhe", []) if g["trangThai"] == "Trong"]
            if len(avail) >= 4:
                chosen_suat = sc["maSuatChieu"]
                free_seats = avail[-4:]
                break
        assert chosen_suat and len(free_seats) >= 4, "Không đủ ghế trống trong DB để chạy kiểm thử!"

        seat_1, seat_2, seat_3, seat_4 = free_seats[0], free_seats[1], free_seats[2], free_seats[3]

        # ------------------------------------------------------------------
        # TC-06: Kiểm tra quy tắc dữ liệu đầu vào (BusinessError)
        # ------------------------------------------------------------------
        r_bad_seats = httpx.post(
            f"{GW}/api/datve",
            headers=auth_headers(tok_kh1),
            json={"maNguoiDung": kh1_id, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [1, 2, 3, 4, 5, 6, 7, 8, 9]},
            timeout=8,
        )
        r_bad_sc = httpx.post(
            f"{GW}/api/suatchieu",
            headers=auth_headers(tok_ad),
            json={"maPhim": 1, "maPhong": 1, "ngayChieu": "2026-12-20", "gioBatDau": "19:00", "gioKetThuc": "21:00", "giaVe": -5000},
            timeout=8,
        )
        r_bad_pay = httpx.post(
            f"{GW}/api/thanhtoan/tao-giao-dich",
            headers=auth_headers(tok_kh1),
            json={"maDatVe": 1, "phuongThuc": "BITCOIN_FAKE"},
            timeout=8,
        )
        ok_06 = (
            r_bad_seats.status_code == 400 and r_bad_seats.json().get("errorType") == "BusinessError" and r_bad_seats.json().get("retryable") is False
            and r_bad_sc.status_code == 400 and r_bad_sc.json().get("errorType") == "BusinessError"
            and r_bad_pay.status_code == 400 and r_bad_pay.json().get("errorType") == "BusinessError"
        )
        record_case(
            "TC-06",
            "Quy tắc nghiệp vụ",
            "Chặn dữ liệu vi phạm quy tắc (>8 ghế, giá vé âm, phương thức thanh toán lạ)",
            "Đặt 9 ghế; tạo suất giá -5000; thanh toán BITCOIN_FAKE",
            "HTTP 400 với errorType=BusinessError, retryable=false",
            f"9 ghế:{r_bad_seats.status_code} ({r_bad_seats.json().get('errorCode')}), giaVe<0:{r_bad_sc.status_code}, payMethod:{r_bad_pay.status_code}",
            ok_06,
        )

        # ------------------------------------------------------------------
        # TC-07: Luồng chính qua 4 dịch vụ gRPC + Anti-IDOR + Trace ID
        # ------------------------------------------------------------------
        custom_cid = f"CID-TEST-{uuid.uuid4().hex[:8].upper()}"
        r_book = httpx.post(
            f"{GW}/api/datve",
            headers=auth_headers(tok_kh1, cid=custom_cid),
            json={"maNguoiDung": kh1_id, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [seat_1["maGheSuatChieu"]]},
            timeout=10,
        )
        assert r_book.status_code in (200, 201), r_book.text
        order_1 = r_book.json()
        order1_id = order_1["maDatVe"]
        created_orders_cleanup.append((order1_id, tok_ad))

        # Kiểm tra Anti-IDOR ngay trên đơn của KH1 khi KH2 cố tình truy cập (TC-05)
        r_idor_get = httpx.get(f"{GW}/api/datve/{order1_id}", headers=auth_headers(tok_kh2), timeout=8)
        r_idor_list = httpx.get(f"{GW}/api/datve/nguoidung/{kh1_id}", headers=auth_headers(tok_kh2), timeout=8)
        r_idor_pay = httpx.post(
            f"{GW}/api/thanhtoan/tao-giao-dich",
            headers=auth_headers(tok_kh2),
            json={"maDatVe": order1_id, "phuongThuc": "VNPAY"},
            timeout=8,
        )
        r_idor_agg = httpx.get(f"{GW}/api/aggregation/datve/{order1_id}", headers=auth_headers(tok_kh2), timeout=8)
        ok_05 = (
            r_idor_get.status_code == 403
            and r_idor_list.status_code == 403
            and r_idor_pay.status_code == 403
            and r_idor_agg.status_code == 403
        )
        record_case(
            "TC-05",
            "Chống IDOR dữ liệu cá nhân",
            "Khách hàng B bị chặn khi cố xem/thanh toán đơn vé hoặc lịch sử của Khách hàng A",
            f"KH2 (#{kh2_id}) gọi GET/POST tới đơn #{order1_id} & lịch sử KH1 (#{kh1_id})",
            "HTTP 403 Forbidden trên toàn bộ 4 điểm truy cập",
            f"GET don:{r_idor_get.status_code}, GET hist:{r_idor_list.status_code}, POST pay:{r_idor_pay.status_code}, GET agg:{r_idor_agg.status_code}",
            ok_05,
        )

        # Kiểm tra không được phát hành vé QR khi đơn mới ở trạng thái ChoThanhToan (một phần TC-09)
        r_early_qr = httpx.post(f"{GW}/api/vedientu/phat-hanh/{order1_id}", headers=auth_headers(tok_kh1), timeout=8)

        # Thanh toán hợp lệ qua chuỗi gRPC Node.js -> C# -> Python + Node.js Thông báo + Idempotency Key
        notif_before = httpx.get(f"{GW}/api/thongbao/chua-doc/{kh1_id}", headers=auth_headers(tok_kh1), timeout=8).json()["soChuaDoc"]
        pay_idem_key = f"IDEM-PAY-{order1_id}-{uuid.uuid4().hex[:6]}"
        r_pay = httpx.post(
            f"{GW}/api/thanhtoan/tao-giao-dich",
            headers=auth_headers(tok_kh1, cid=custom_cid, idem=pay_idem_key),
            json={"maDatVe": order1_id, "phuongThuc": "VNPAY"},
            timeout=15,
        )
        assert r_pay.status_code == 200, r_pay.text
        pay_data = r_pay.json()
        pay1_id = pay_data["maThanhToan"]
        qr_1 = pay_data["danhSachMaQR"][0]
        notif_after = httpx.get(f"{GW}/api/thongbao/chua-doc/{kh1_id}", headers=auth_headers(tok_kh1), timeout=8).json()["soChuaDoc"]

        ok_07 = (
            order_1["trangThai"] == "ChoThanhToan"
            and pay_data["thanhCong"] is True
            and qr_1.startswith("CINEGO-")
            and notif_after == notif_before + 1
        )
        record_case(
            "TC-07",
            "Phối hợp đa dịch vụ gRPC",
            "Luồng 4 dịch vụ gRPC: Đặt vé (C#) -> Giữ ghế (Python) -> Thanh toán (Node) -> Xuất QR (C#) + Thông báo (Node)",
            f"Đơn #{order1_id}, Ghế #{seat_1['maGheSuatChieu']}, PTTT=VNPAY, CID={custom_cid}",
            "Đơn ChoThanhToan -> DaThanhToan, sinh mã QR CINEGO-..., hộp thư KH tăng +1",
            f"MaDatVe=#{order1_id}, MaTT=#{pay1_id}, QR={qr_1}, Unread:{notif_before}->{notif_after}",
            ok_07,
        )

        # ------------------------------------------------------------------
        # TC-08: Chống đặt trùng ghế đang được giữ/đã đặt (BusinessError)
        # ------------------------------------------------------------------
        r_dup_seat = httpx.post(
            f"{GW}/api/datve",
            headers=auth_headers(tok_kh2),
            json={"maNguoiDung": kh2_id, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [seat_1["maGheSuatChieu"]]},
            timeout=8,
        )
        ok_08 = (
            r_dup_seat.status_code == 400
            and r_dup_seat.json().get("errorType") == "BusinessError"
            and r_dup_seat.json().get("retryable") is False
        )
        record_case(
            "TC-08",
            "Quy tắc tranh chấp ghế",
            "Chặn đặt trùng ghế đã thanh toán/đang giữ qua gRPC SuatChieuGrpc",
            f"KH2 cố đặt lại ghế #{seat_1['maGheSuatChieu']} đã bán cho KH1",
            "HTTP 400 BusinessError (retryable=false)",
            f"Status={r_dup_seat.status_code}, Error={r_dup_seat.json().get('message')}",
            ok_08,
        )

        # ------------------------------------------------------------------
        # TC-11: Chống xử lý trùng bằng X-Idempotency-Key
        # ------------------------------------------------------------------
        r_pay_replay = httpx.post(
            f"{GW}/api/thanhtoan/tao-giao-dich",
            headers=auth_headers(tok_kh1, cid=custom_cid, idem=pay_idem_key),
            json={"maDatVe": order1_id, "phuongThuc": "VNPAY"},
            timeout=10,
        )
        notif_after_replay = httpx.get(f"{GW}/api/thongbao/chua-doc/{kh1_id}", headers=auth_headers(tok_kh1), timeout=8).json()["soChuaDoc"]
        ok_11 = (
            r_pay_replay.status_code == 200
            and r_pay_replay.headers.get("x-idempotency-replayed") == "true"
            and r_pay_replay.json().get("maThanhToan") == pay1_id
            and notif_after_replay == notif_after
        )
        record_case(
            "TC-11",
            "Chống xử lý trùng Idempotency",
            "Gửi lặp lại POST thanh toán cùng X-Idempotency-Key trả kết quả cũ, không tạo giao dịch mới",
            f"Gửi lại POST /api/thanhtoan/tao-giao-dich với Key={pay_idem_key}",
            "HTTP 200 kèm X-Idempotency-Replayed=true, MaThanhToan không đổi, không tăng thông báo",
            f"Replayed={r_pay_replay.headers.get('x-idempotency-replayed')}, MaTT=#{r_pay_replay.json().get('maThanhToan')}, Unread={notif_after_replay}",
            ok_11,
        )

        # ------------------------------------------------------------------
        # TC-10: Soát vé QR Check-in 2 lần liên tiếp (Chống dùng lại vé)
        # ------------------------------------------------------------------
        r_scan_1 = httpx.post(f"{GW}/api/vedientu/soat-ve", headers=auth_headers(tok_nv), json={"maQR": qr_1}, timeout=8)
        r_scan_2 = httpx.post(f"{GW}/api/vedientu/soat-ve", headers=auth_headers(tok_nv), json={"maQR": qr_1}, timeout=8)
        s1 = r_scan_1.json()
        s2 = r_scan_2.json()
        ok_10 = s1.get("hopLe") is True and s1.get("trangThai") == "DaSuDung" and s2.get("hopLe") is False
        record_case(
            "TC-10",
            "Soát vé QR & Tái kiểm",
            "Nhân viên quét vé QR lần 1 thành công (DaSuDung); quét lại lần 2 bị từ chối",
            f"POST /api/vedientu/soat-ve (2 lần cho QR={qr_1})",
            "Lần 1 hopLe=true (DaSuDung); Lần 2 hopLe=false (đã được soát)",
            f"Lan1={s1.get('hopLe')}({s1.get('trangThai')}), Lan2={s2.get('hopLe')}({s2.get('thongBao')})",
            ok_10,
        )

        # ------------------------------------------------------------------
        # TC-09: Máy trạng thái đơn đặt vé (Chặn chuyển trạng thái sai quy trình)
        # ------------------------------------------------------------------
        # Không thể quay ngược DaThanhToan -> ChoThanhToan
        r_back = httpx.put(
            f"{GW}/api/datve/{order1_id}/trang-thai",
            headers=auth_headers(tok_ad),
            json={"trangThai": "ChoThanhToan"},
            timeout=8,
        )
        # Tạo đơn 2 rồi hủy (ChoThanhToan -> DaHuy), sau đó thử chuyển DaHuy -> DaThanhToan (phải bị chặn 409)
        r_b2 = httpx.post(
            f"{GW}/api/datve",
            headers=auth_headers(tok_kh1),
            json={"maNguoiDung": kh1_id, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [seat_2["maGheSuatChieu"]]},
            timeout=8,
        )
        order2_id = r_b2.json()["maDatVe"]
        created_orders_cleanup.append((order2_id, tok_ad))
        r_c2 = httpx.post(f"{GW}/api/datve/{order2_id}/huy", headers=auth_headers(tok_kh1), timeout=8)
        r_revive = httpx.put(
            f"{GW}/api/datve/{order2_id}/trang-thai",
            headers=auth_headers(tok_ad),
            json={"trangThai": "DaThanhToan"},
            timeout=8,
        )
        ok_09 = (
            r_early_qr.status_code == 409
            and r_back.status_code == 409
            and r_c2.status_code == 200
            and r_revive.status_code == 409
            and r_revive.json().get("errorCode") == "INVALID_STATE_TRANSITION"
        )
        record_case(
            "TC-09",
            "Máy trạng thái đơn vé",
            "Chặn xuất QR khi chưa thanh toán; chặn quay ngược DaThanhToan->ChoThanhToan và DaHuy->DaThanhToan",
            f"Xuất QR khi ChoThanhToan; chuyển ngược #{order1_id}; hủy #{order2_id} rồi ép sang DaThanhToan",
            "Tất cả chuyển trạng thái sai đều bị chặn HTTP 409 INVALID_STATE_TRANSITION",
            f"EarlyQR:{r_early_qr.status_code}, Back:{r_back.status_code}, Revive:{r_revive.status_code}({r_revive.json().get('errorCode')})",
            ok_09,
        )

        # ------------------------------------------------------------------
        # TC-12: Tái sử dụng dịch vụ dùng chung (Hoàn tiền giải phóng ghế qua gRPC + Chặn hoàn tiền 2 lần)
        # ------------------------------------------------------------------
        r_ref_1 = httpx.post(f"{GW}/api/thanhtoan/{pay1_id}/hoan-tien", headers=auth_headers(tok_nv), timeout=10)
        r_ref_2 = httpx.post(f"{GW}/api/thanhtoan/{pay1_id}/hoan-tien", headers=auth_headers(tok_nv), timeout=10)
        # Xác minh ghế 1 đã trở lại trạng thái Trong và KH2 đặt lại được (tái sử dụng DichVuDatVe + SuatChieuGrpc)
        r_rebook = httpx.post(
            f"{GW}/api/datve",
            headers=auth_headers(tok_kh2),
            json={"maNguoiDung": kh2_id, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [seat_1["maGheSuatChieu"]]},
            timeout=8,
        )
        if r_rebook.status_code in (200, 201):
            created_orders_cleanup.append((r_rebook.json()["maDatVe"], tok_ad))
        ok_12 = (
            r_ref_1.status_code == 200
            and r_ref_2.status_code == 409
            and r_ref_2.json().get("errorCode") == "PAYMENT_ALREADY_REFUNDED"
            and r_rebook.status_code in (200, 201)
        )
        record_case(
            "TC-12",
            "Tái sử dụng & Hoàn tiền",
            "Luồng hoàn tiền tái sử dụng DatVeGrpc & SuatChieuGrpc giải phóng ghế; chặn hoàn tiền trùng lần 2",
            f"Hoàn tiền GD #{pay1_id} (2 lần) -> đặt lại ghế #{seat_1['maGheSuatChieu']}",
            "Lần 1 hoàn tiền 200; Lần 2 chặn 409 PAYMENT_ALREADY_REFUNDED; ghế 1 mở bán lại được",
            f"Ref1:{r_ref_1.status_code}, Ref2:{r_ref_2.status_code}({r_ref_2.json().get('errorCode')}), Rebook:{r_rebook.status_code}",
            ok_12,
        )

        # ------------------------------------------------------------------
        # TC-13: Kiểm thử Timeout / Lỗi kết nối & Conditional Bounded Retry
        # ------------------------------------------------------------------
        print("  [...] Tam dung DichVuQuanLySuatChieu de mo phong loi ket noi gRPC va kiem tra Retry...")
        stop_service("DichVuQuanLySuatChieu")
        time.sleep(0.8)

        # GET an toàn -> phải retry 2 lần (attempts = 3) -> trả 503 ConnectionError retryable=true
        cid_get_down = f"CID-RETRY-GET-{uuid.uuid4().hex[:6]}"
        r_get_down = httpx.get(f"{GW}/api/suatchieu", headers={"X-Correlation-Id": cid_get_down}, timeout=15)
        # POST KHÔNG có Idempotency-Key -> KHÔNG được retry (attempts = 1)
        cid_post_noret = f"CID-NORETRY-{uuid.uuid4().hex[:6]}"
        r_post_no_idem = httpx.post(
            f"{GW}/api/datve",
            headers=auth_headers(tok_kh1, cid=cid_post_noret),
            json={"maNguoiDung": kh1_id, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [seat_3["maGheSuatChieu"]]},
            timeout=15,
        )
        # POST CÓ Idempotency-Key -> có retry (attempts = 3) & trả 503 retryable=true
        r_post_with_idem = httpx.post(
            f"{GW}/api/datve",
            headers=auth_headers(tok_kh1, idem=f"RETRY-BOOK-{uuid.uuid4().hex[:6]}"),
            json={"maNguoiDung": kh1_id, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [seat_3["maGheSuatChieu"]]},
            timeout=20,
        )

        # Khởi động lại DichVuQuanLySuatChieu ngay sau khi đo
        start_service("DichVuQuanLySuatChieu")
        time.sleep(0.8)

        tr_get = httpx.get(f"{GW}/api/gateway/traces/{cid_get_down}", timeout=8).json().get("traces", [{}])[0]
        tr_post = httpx.get(f"{GW}/api/gateway/traces/{cid_post_noret}", timeout=8).json().get("traces", [{}])[0]

        ok_13 = (
            r_get_down.status_code == 503
            and r_get_down.json().get("errorType") == "ConnectionError"
            and r_get_down.json().get("retryable") is True
            and tr_get.get("attempts") == 3
            and r_post_no_idem.status_code == 503
            and r_post_no_idem.json().get("errorType") == "ConnectionError"
            and tr_post.get("attempts") == 1
            and r_post_with_idem.status_code == 503
            and r_post_with_idem.json().get("retryable") is True
        )
        record_case(
            "TC-13",
            "Xử lý lỗi & Retry có điều kiện",
            "Phân biệt ConnectionError (503, retryable=true) với BusinessError; xác nhận retry giới hạn",
            "Tắt DichVuQuanLySuatChieu rồi gọi GET /api/suatchieu & POST /api/datve (có/không Idempotency-Key)",
            "GET retry 3 lần (503); POST không Idempotency không retry (attempts=1, 503); sau đó tự phục hồi",
            f"GET->{r_get_down.status_code}(attempts={tr_get.get('attempts')}), POST_NoIdem->{r_post_no_idem.status_code}(attempts={tr_post.get('attempts')}), POST_Idem->{r_post_with_idem.status_code}",
            ok_13,
        )

        # ------------------------------------------------------------------
        # TC-14: Truy vết Correlation ID xuyên dịch vụ qua /api/gateway/traces/{cid}
        # ------------------------------------------------------------------
        r_trace = httpx.get(f"{GW}/api/gateway/traces/{custom_cid}", timeout=8)
        tr_json = r_trace.json()
        ok_14 = (
            r_trace.status_code == 200
            and tr_json.get("correlationId") == custom_cid
            and tr_json.get("count", 0) >= 2
            and r_book.headers.get("x-correlation-id") == custom_cid
        )
        record_case(
            "TC-14",
            "Nhật ký & Truy vết Correlation ID",
            "Truy xuất đầy đủ chuỗi bước xử lý theo Correlation ID tại /api/gateway/traces/{cid}",
            f"GET /api/gateway/traces/{custom_cid}",
            "Trả >= 2 bản ghi trace (POST /api/datve & POST /api/thanhtoan) khớp đúng Correlation ID",
            f"Count={tr_json.get('count')}, Paths={[t['path'] for t in tr_json.get('traces', [])]}",
            ok_14,
        )

        # ------------------------------------------------------------------
        # TC-15: Kiểm thử thực tế 2 Ứng dụng Web MVC qua JWT Session
        # ------------------------------------------------------------------
        with httpx.Client(follow_redirects=False, timeout=10) as cust_cli:
            r_home = cust_cli.get("http://127.0.0.1:5254/")
            r_anon_seat = cust_cli.get(f"http://127.0.0.1:5254/DatVe/ChonGhe/{chosen_suat}")
            # Lấy Antiforgery cookie/form token để đăng nhập thật trên MVC
            r_login_page = cust_cli.get("http://127.0.0.1:5254/TaiKhoan/DangNhap")
            import re
            m = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', r_login_page.text)
            rvt = m.group(1) if m else ""
            r_mvc_login = cust_cli.post(
                "http://127.0.0.1:5254/TaiKhoan/DangNhap",
                data={"email": "buituananh@gmail.com", "matKhau": "123456", "__RequestVerificationToken": rvt},
            )
            r_seat_auth = cust_cli.get(f"http://127.0.0.1:5254/DatVe/ChonGhe/{chosen_suat}")
            r_hist_auth = cust_cli.get("http://127.0.0.1:5254/LichSuDatVe")

        with httpx.Client(follow_redirects=False, timeout=10) as adm_cli:
            r_adm_anon = adm_cli.get("http://127.0.0.1:5074/QuanLyDatVe")
            r_adm_login_pg = adm_cli.get("http://127.0.0.1:5074/TaiKhoan/DangNhap")
            m2 = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', r_adm_login_pg.text)
            rvt2 = m2.group(1) if m2 else ""
            # Khách hàng bị từ chối ở trang Quản trị
            r_adm_kh = adm_cli.post(
                "http://127.0.0.1:5074/TaiKhoan/DangNhap",
                data={"email": "buituananh@gmail.com", "matKhau": "123456", "__RequestVerificationToken": rvt2},
            )
            # Nhân viên đăng nhập thành công -> vào được Quản lý Đặt vé, bị chặn Quản lý User
            r_adm_nv = adm_cli.post(
                "http://127.0.0.1:5074/TaiKhoan/DangNhap",
                data={"email": "nhanvien@cinego.vn", "matKhau": "123456", "__RequestVerificationToken": rvt2},
            )
            r_nv_bookings_pg = adm_cli.get("http://127.0.0.1:5074/QuanLyDatVe")
            r_nv_users_pg = adm_cli.get("http://127.0.0.1:5074/QuanLyNguoiDung")

        ok_15 = (
            r_home.status_code == 200
            and r_anon_seat.status_code == 302
            and r_mvc_login.status_code == 302
            and r_seat_auth.status_code == 200
            and r_hist_auth.status_code == 200
            and r_adm_anon.status_code == 302
            and r_adm_kh.status_code == 200 and "Từ chối truy cập" in html.unescape(r_adm_kh.text)
            and r_adm_nv.status_code == 302
            and r_nv_bookings_pg.status_code == 200
            and r_nv_users_pg.status_code == 302
        )
        record_case(
            "TC-15",
            "Giao diện Web MVC & JWT Session",
            "Web Khách hàng (:5254) giữ JWT gọi Gateway chọn ghế/lịch sử; Web Quản trị (:5074) chặn KhachHang & kiểm soát RBAC NhanVien",
            "Luồng đăng nhập & truy cập MVC thật trên cả GiaoDienKhachHang và GiaoDienQuanTri",
            "Khách xem chọn ghế (200), lịch sử (200); Admin từ chối KhachHang, NhanVien vào QuanLyDatVe (200) & bị chặn QuanLyNguoiDung (302)",
            f"Cust(Seat={r_seat_auth.status_code}, Hist={r_hist_auth.status_code}); Admin(KH_Deny={r_adm_kh.status_code}, NV_Bookings={r_nv_bookings_pg.status_code}, NV_Users={r_nv_users_pg.status_code})",
            ok_15,
        )

        # ------------------------------------------------------------------
        # TC-16: Yêu cầu đồng thời — 5 luồng song song cùng tranh 1 ghế trống cuối
        # ------------------------------------------------------------------
        def _race_book(idx: int):
            tok_use = tok_kh1 if idx % 2 == 0 else tok_kh2
            uid_use = kh1_id if idx % 2 == 0 else kh2_id
            resp = httpx.post(
                f"{GW}/api/datve",
                headers=auth_headers(tok_use, cid=f"CID-RACE-{idx}"),
                json={"maNguoiDung": uid_use, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [seat_4["maGheSuatChieu"]]},
                timeout=15,
            )
            return resp.status_code, resp.json()

        with ThreadPoolExecutor(max_workers=5) as pool:
            race_results = list(pool.map(_race_book, range(5)))

        race_wins = [b for st, b in race_results if st in (200, 201)]
        race_loses = [b for st, b in race_results if st == 400 and b.get("errorType") == "BusinessError"]
        for wb in race_wins:
            if "maDatVe" in wb:
                created_orders_cleanup.append((wb["maDatVe"], tok_ad))

        ok_16 = len(race_wins) == 1 and len(race_loses) == 4
        record_case(
            "TC-16",
            "Tình huống 1: Yêu cầu đồng thời",
            "5 luồng đặt đồng thời cùng 1 ghế cuối (UPDLOCK, ROWLOCK, HOLDLOCK): đúng 1 thắng, 4 thua sạch",
            f"5 request song song POST /api/datve cùng tranh ghế #{seat_4['maGheSuatChieu']}",
            "1 request thành công (201) + 4 request bị chặn xung đột (400 BusinessError)",
            f"Thắng={len(race_wins)} (MaDatVe=#{race_wins[0].get('maDatVe') if race_wins else '-'}), Chặn={len(race_loses)}/4",
            ok_16,
        )

        # ------------------------------------------------------------------
        # TC-17: Gia hạn theo trạng thái + Lỗi giữa quy trình tự động xử lý bù
        # ------------------------------------------------------------------
        r_b17 = httpx.post(
            f"{GW}/api/datve",
            headers=auth_headers(tok_kh1),
            json={"maNguoiDung": kh1_id, "maSuatChieu": chosen_suat, "danhSachMaGheSuatChieu": [seat_3["maGheSuatChieu"]]},
            timeout=10,
        )
        assert r_b17.status_code in (200, 201), r_b17.text
        order17_id = r_b17.json()["maDatVe"]
        created_orders_cleanup.append((order17_id, tok_ad))

        # Gia hạn giữ ghế +5 phút khi đơn đang ChoThanhToan -> phải thành công 200
        r_ext_ok = httpx.post(f"{GW}/api/datve/{order17_id}/gia-han", headers=auth_headers(tok_kh1), timeout=8)
        # Gọi thanh toán mô phỏng Lỗi giữa quy trình (sau khi đã ghi ChoXuLy thì bước xác nhận vé fail)
        r_mid_fail = httpx.post(
            f"{GW}/api/thanhtoan/tao-giao-dich",
            headers={**auth_headers(tok_kh1, cid=f"CID-MIDFAIL-{order17_id}"), "X-Simulate-Fault": "mid-process-fail"},
            json={"maDatVe": order17_id, "phuongThuc": "VNPAY"},
            timeout=10,
        )
        mid_body = r_mid_fail.json()
        # Kiểm tra đơn đặt vé #order17_id vẫn ở ChoThanhToan (không bị chốt khống DaThanhToan)
        r_ord17_check = httpx.get(f"{GW}/api/datve/{order17_id}", headers=auth_headers(tok_kh1), timeout=8).json()

        ok_17 = (
            r_ext_ok.status_code == 200
            and r_mid_fail.status_code == 422
            and mid_body.get("errorType") == "MidProcessCompensation"
            and mid_body.get("compensated") is True
            and mid_body.get("trangThaiThanhToan") == "ThatBai"
            and r_ord17_check.get("trangThai") == "ChoThanhToan"
        )
        record_case(
            "TC-17",
            "Tình huống 3 & 4: Lỗi giữa quy trình & Gia hạn",
            "Gia hạn giữ ghế khi ChoThanhToan (200); Lỗi giữa quy trình tự động bù ThanhToan->ThatBai, giữ đơn an toàn",
            f"Gia hạn #{order17_id}; POST thanh toán kèm X-Simulate-Fault=mid-process-fail",
            "Gia hạn 200; Lỗi giữa quy trình trả 422 compensated=true (ThatBai) & đơn giữ nguyên ChoThanhToan",
            f"GiaHan={r_ext_ok.status_code}, MidFail={r_mid_fail.status_code}(TT={mid_body.get('trangThaiThanhToan')}, Don={r_ord17_check.get('trangThai')})",
            ok_17,
        )

        # ------------------------------------------------------------------
        # TC-18: Chậm phản hồi (Trạng thái chưa rõ ChoXuLy) -> Tra cứu & Đối soát phục hồi + Chặn gia hạn sau thanh toán
        # ------------------------------------------------------------------
        r_slow = httpx.post(
            f"{GW}/api/thanhtoan/tao-giao-dich",
            headers={**auth_headers(tok_kh1, cid=f"CID-SLOW-{order17_id}"), "X-Simulate-Fault": "slow-timeout-after-commit"},
            json={"maDatVe": order17_id, "phuongThuc": "VNPAY"},
            timeout=10,
        )
        slow_body = r_slow.json()
        # Tra cứu kết quả khi nghi ngờ chậm phản hồi (trước khi quyết định gửi lại hay hủy)
        r_lookup = httpx.get(f"{GW}/api/thanhtoan/tra-cuu?maDatVe={order17_id}", headers=auth_headers(tok_kh1), timeout=8)
        lookup_state = r_lookup.json().get("giaoDich", {}).get("trangThai")

        # Gọi đối soát để đồng bộ trạng thái thật từ DichVuDatVe mà KHÔNG thu tiền lại lần 2
        r_reconcile = httpx.post(f"{GW}/api/thanhtoan/doi-soat/{order17_id}", headers=auth_headers(tok_kh1), timeout=10)
        rec_body = r_reconcile.json()

        # Xác minh sau khi đã DaThanhToan thì không được gia hạn giữ ghế nữa (409 CANNOT_EXTEND_ORDER)
        r_ext_after = httpx.post(f"{GW}/api/datve/{order17_id}/gia-han", headers=auth_headers(tok_kh1), timeout=8)

        ok_18 = (
            r_slow.status_code == 202
            and slow_body.get("errorType") == "UncertainOutcome"
            and slow_body.get("trangThaiThanhToan") == "ChoXuLy"
            and r_lookup.status_code == 200 and lookup_state == "ChoXuLy"
            and r_reconcile.status_code == 200
            and rec_body.get("reconciled") is True
            and rec_body.get("action") == "CONFIRMED_FROM_DOWNSTREAM_TRUTH"
            and rec_body.get("trangThaiThanhToan") == "ThanhCong"
            and len(rec_body.get("danhSachMaQR", [])) == 1
            and r_ext_after.status_code == 409
            and r_ext_after.json().get("errorCode") == "CANNOT_EXTEND_ORDER"
        )
        record_case(
            "TC-18",
            "Trạng thái chưa rõ & Đối soát",
            "Chậm phản hồi giữ ChoXuLy (202) -> Tra cứu (ChoXuLy) -> Đối soát đồng bộ ThanhCong + lấy QR không trừ trùng; chặn gia hạn sau TT",
            f"Thanh toán #{order17_id} slow-timeout-after-commit -> tra-cuu -> doi-soat -> thử gia-han lại",
            "202 ChoXuLy -> tra-cuu=ChoXuLy -> doi-soat=ThanhCong + QR -> gia-han sau TT bị chặn 409",
            f"Slow={r_slow.status_code}({lookup_state}), Reconcile={rec_body.get('action')}({rec_body.get('trangThaiThanhToan')}), ExtAfter={r_ext_after.status_code}",
            ok_18,
        )

        # ------------------------------------------------------------------
        # TC-19: Ràng buộc Email & Mật khẩu mạnh khi Đăng ký
        # ------------------------------------------------------------------
        bad_emails = ["khong-hop-le", "user@nodot", "user name@gmail.com"]
        bad_email_statuses = []
        for em in bad_emails:
            rb = httpx.post(
                f"{GW}/api/nguoidung/dang-ky",
                json={"hoTen": "Test Email", "email": em, "matKhau": "CineGo@2026!"},
                timeout=8,
            )
            bad_email_statuses.append(rb.status_code)

        weak_passwords = ["Ab1!", "abcdefgh1!", "ABCDEFGH1!", "Abcdefgh!", "Abcdefgh1", "Abc def1!"]
        weak_pw_statuses = []
        for pw in weak_passwords:
            rpw = httpx.post(
                f"{GW}/api/nguoidung/dang-ky",
                json={"hoTen": "Test Weak PW", "email": f"weak_{uuid.uuid4().hex[:6]}@cinego.vn", "matKhau": pw},
                timeout=8,
            )
            weak_pw_statuses.append((rpw.status_code, rpw.json().get("errorType") if rpw.text else None))

        strong_email = f"test_strong_{uuid.uuid4().hex[:8]}@cinego.vn"
        strong_pw = "CineGo@2026!"
        r_reg_ok = httpx.post(
            f"{GW}/api/nguoidung/dang-ky",
            json={"hoTen": "Người Dùng Mật Khẩu Mạnh", "email": strong_email, "matKhau": strong_pw, "soDienThoai": "0912345678"},
            timeout=10,
        )
        reg_body = r_reg_ok.json() if r_reg_ok.text else {}
        new_uid = reg_body.get("maNguoiDung")
        st_new_login, tok_new_login, _ = login_jwt(strong_email, strong_pw)
        if new_uid:
            httpx.delete(f"{GW}/api/nguoidung/{new_uid}", headers=auth_headers(tok_ad), timeout=8)

        ok_19 = (
            all(st == 400 for st in bad_email_statuses)
            and all(st == 400 and et == "ValidationError" for st, et in weak_pw_statuses)
            and r_reg_ok.status_code in (200, 201)
            and bool(reg_body.get("token"))
            and st_new_login == 200
            and bool(tok_new_login)
        )
        record_case(
            "TC-19",
            "Ràng buộc Email & Mật khẩu Đăng ký",
            "Từ chối email sai định dạng & mật khẩu thiếu thường/hoa/số/đặc biệt/khoảng trắng/<8 ký tự (400); chấp nhận mật khẩu mạnh (201) & đăng nhập được",
            f"3 email sai, 6 mật khẩu yếu, 1 tài khoản hợp lệ ({strong_email})",
            "Email sai & MK yếu trả 400 ValidationError; Đăng ký mạnh 201 + Đăng nhập 200",
            f"BadEmails={bad_email_statuses}, WeakPWs={[s for s, _ in weak_pw_statuses]}, RegOK={r_reg_ok.status_code}, LoginOK={st_new_login}",
            ok_19,
        )

        # ------------------------------------------------------------------
        # TC-20: Xem chi tiết thẻ vé điện tử theo chủ sở hữu & Anti-IDOR
        # ------------------------------------------------------------------
        tickets_order1 = httpx.get(f"{GW}/api/vedientu/datve/{order1_id}", headers=auth_headers(tok_kh1), timeout=8).json()
        ve1_id = tickets_order1[0]["maVe"] if tickets_order1 else 0
        r_ve_owner = httpx.get(f"{GW}/api/vedientu/{ve1_id}", headers=auth_headers(tok_kh1), timeout=8)
        r_ve_idor = httpx.get(f"{GW}/api/vedientu/{ve1_id}", headers=auth_headers(tok_kh2), timeout=8)

        with httpx.Client(follow_redirects=False, timeout=10) as mvc_cli:
            r_lp = mvc_cli.get("http://127.0.0.1:5254/TaiKhoan/DangNhap")
            m_lp = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', r_lp.text)
            rvt_lp = m_lp.group(1) if m_lp else ""
            mvc_cli.post(
                "http://127.0.0.1:5254/TaiKhoan/DangNhap",
                data={"email": "buituananh@gmail.com", "matKhau": "123456", "__RequestVerificationToken": rvt_lp},
            )
            r_mvc_ticket = mvc_cli.get(f"http://127.0.0.1:5254/VeDienTu/ChiTiet/{ve1_id}")

        ok_20 = (
            ve1_id > 0
            and r_ve_owner.status_code == 200
            and r_ve_idor.status_code == 403
            and r_mvc_ticket.status_code == 200
        )
        record_case(
            "TC-20",
            "Xem Thẻ Vé Điện Tử & Anti-IDOR",
            "Chủ sở hữu xem được GET /api/vedientu/{id} (200) và trang MVC /VeDienTu/ChiTiet/{id} (200); người dùng khác bị chặn 403",
            f"KH1 & KH2 truy cập Vé #{ve1_id} của Đơn #{order1_id}",
            "Gateway KH1=200, KH2=403; Web MVC /VeDienTu/ChiTiet=200",
            f"Ve=#{ve1_id}, GW_KH1={r_ve_owner.status_code}, GW_KH2={r_ve_idor.status_code}, MVC_ChiTiet={r_mvc_ticket.status_code}",
            ok_20,
        )

        print(f"\n=== HOAN TAT KIEM THU TICH HOP: {len([x for x in results if x['status'] == 'PASS'])}/{len(results)} PASS ===")
    finally:
        # Dọn dẹp đơn test để giữ sạch CSDL mẫu
        for oid, ad_tok in reversed(created_orders_cleanup):
            try:
                httpx.delete(f"{GW}/api/datve/{oid}", headers=auth_headers(ad_tok), timeout=5)
            except Exception:
                pass
        for s_name in list(procs.keys()):
            stop_service(s_name)

        # Lưu kết quả ra JSON & Markdown
        out_json = os.path.join(ROOT, "tests", "ket_qua_kiem_thu.json")
        with open(out_json, "w", encoding="utf-8") as f:
            json.dump({
                "timestamp": datetime.now().isoformat(),
                "totalCases": len(results),
                "passedCases": len([r for r in results if r["status"] == "PASS"]),
                "cases": results,
            }, f, ensure_ascii=False, indent=2)

        out_md = os.path.join(ROOT, "tests", "BAO_CAO_KIEM_THU.md")
        lines = [
            "# Báo cáo Kiểm thử Tích hợp Tự động — CineGo Polyglot SOA + gRPC",
            f"- Thời gian chạy: `{datetime.now().strftime('%Y-%m-%d %H:%M:%S')}`",
            f"- Tổng kết: **{len([r for r in results if r['status'] == 'PASS'])}/{len(results)} PASS**",
            "",
            "| Mã TC | Nhóm kiểm thử | Tên tình huống | Dữ liệu đầu vào | Kết quả mong đợi | Kết quả thực tế | Trạng thái |",
            "| :--- | :--- | :--- | :--- | :--- | :--- | :--- |",
        ]
        for r in results:
            lines.append(
                f"| {r['tcId']} | {r['category']} | {r['title']} | {r['input']} | {r['expected']} | {r['actual']} | **{r['status']}** |"
            )
        with open(out_md, "w", encoding="utf-8") as f:
            f.write("\n".join(lines))
        print("Saved:", out_json, "and", out_md)


if __name__ == "__main__":
    main()
