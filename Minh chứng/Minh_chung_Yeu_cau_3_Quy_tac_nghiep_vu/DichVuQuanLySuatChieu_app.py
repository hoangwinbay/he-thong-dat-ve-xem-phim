import asyncio
import os
from contextlib import asynccontextmanager
from datetime import date, datetime, time, timedelta
from typing import Any, Optional
import grpc
import httpx
import pyodbc
import uvicorn
from fastapi import FastAPI, Query, Request
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse

import cinego_gateway_pb2
import cinego_gateway_pb2_grpc
import suatchieu_service_pb2
import suatchieu_service_pb2_grpc

GRPC_PORT = int(os.getenv("GRPC_PORT", "6053"))
_grpc_server: Optional[grpc.aio.Server] = None


class SuatChieuGatewayGrpcServicer(cinego_gateway_pb2_grpc.CineGoServiceNodeServicer):
    async def CheckHealth(self, request, context):
        return cinego_gateway_pb2.HealthCheckReply(
            service_name="DichVuQuanLySuatChieu",
            language="Python (FastAPI + gRPC Server)",
            protocol="gRPC (HTTP/2 + Protobuf)",
            grpc_port=GRPC_PORT,
            status="Running",
            timestamp=datetime.now().isoformat(),
        )

    async def InvokeOperation(self, request, context):
        cid = request.correlation_id or f"CID-PY-{int(datetime.now().timestamp())}"
        print(f"[CorrelationId={cid}] [DichVuQuanLySuatChieu] gRPC {request.method} {request.path}")
        url = request.path if request.path.startswith("/") else f"/{request.path}"
        if request.query_string:
            qs = request.query_string.lstrip("?")
            if qs:
                url = f"{url}?{qs}"
        body_bytes = request.json_body.encode("utf-8") if request.json_body else None
        headers = {"content-type": "application/json", "x-correlation-id": cid}
        async with httpx.AsyncClient(
            transport=httpx.ASGITransport(app=app), base_url="http://grpc.internal"
        ) as client:
            resp = await client.request(
                method=request.method.upper(), url=url, content=body_bytes, headers=headers
            )
        err_type = "" if resp.status_code < 400 else ("ServiceError" if resp.status_code >= 500 else "BusinessError")
        return cinego_gateway_pb2.GrpcOperationReply(
            status_code=resp.status_code,
            json_body=resp.text,
            content_type=resp.headers.get("content-type", "application/json"),
            error_message="" if resp.status_code < 400 else resp.text,
            error_type=err_type,
            correlation_id=cid,
        )


class SuatChieuDomainGrpcServicer(suatchieu_service_pb2_grpc.SuatChieuGrpcServicer):
    """Hợp đồng gRPC Liên dịch vụ (East-West): DichVuDatVe (C#) gọi trực tiếp sang Python qua HTTP/2 Protobuf."""

    async def KiemTraVaGiuGhe(self, request, context):
        cid = request.correlation_id or "-"
        ma_sc = int(request.ma_suat_chieu)
        seat_ids = [int(x) for x in request.danh_sach_ma_ghe_suat_chieu]
        hold_minutes = int(request.so_phut_giu) if request.so_phut_giu > 0 else 10
        print(f"[CorrelationId={cid}] [SuatChieuGrpc] KiemTraVaGiuGhe suat=#{ma_sc}, ghe={seat_ids}")

        if ma_sc <= 0 or not seat_ids:
            return suatchieu_service_pb2.GiuGheReply(
                thanh_cong=False,
                thong_bao="Danh sách ghế hoặc mã suất chiếu không hợp lệ!",
            )

        def _lock_and_hold_sync():
            with get_conn() as conn:
                conn.autocommit = False
                cur = conn.cursor()
                try:
                    # 1. Tự động giải phóng ghế giữ đã quá hạn 10 phút
                    cur.execute(
                        """
                        UPDATE GheSuatChieu WITH (ROWLOCK)
                        SET TrangThai = N'Trong', ThoiGianHetHan = NULL
                        WHERE MaSuatChieu = ? AND TrangThai = N'DangGiu'
                          AND ThoiGianHetHan IS NOT NULL AND ThoiGianHetHan < GETDATE()
                        """,
                        (ma_sc,),
                    )

                    # 2. Khóa bi quan mức dòng (Pessimistic Row-level Locking: UPDLOCK, ROWLOCK, HOLDLOCK)
                    # để cô lập nhiều yêu cầu đồng thời cùng tranh một ghế cuối
                    placeholders = ",".join("?" for _ in seat_ids)
                    cur.execute(
                        f"""
                        SELECT gsc.MaGheSuatChieu, gsc.MaGhe, RTRIM(g.HangGhe) AS HangGhe,
                               g.SoGhe, g.LoaiGhe, gsc.GiaVe, gsc.TrangThai
                        FROM GheSuatChieu gsc WITH (UPDLOCK, ROWLOCK, HOLDLOCK)
                        JOIN GheNgoi g ON g.MaGhe = gsc.MaGhe
                        WHERE gsc.MaSuatChieu = ? AND gsc.MaGheSuatChieu IN ({placeholders})
                        """,
                        [ma_sc, *seat_ids],
                    )
                    rows = cur.fetchall()
                    if len(rows) != len(seat_ids):
                        conn.rollback()
                        return suatchieu_service_pb2.GiuGheReply(
                            thanh_cong=False,
                            thong_bao="Một số ghế không tồn tại trong suất chiếu này!",
                        )

                    unavailable = [r for r in rows if r.TrangThai != "Trong"]
                    if unavailable:
                        names = ", ".join(f"{r.HangGhe}{r.SoGhe}" for r in unavailable)
                        conn.rollback()
                        return suatchieu_service_pb2.GiuGheReply(
                            thanh_cong=False,
                            thong_bao=f"Các ghế sau đã được người khác giữ hoặc đặt: {names}",
                        )

                    # 3. Cập nhật nguyên tử có điều kiện (Atomic Guarded UPDATE WHERE TrangThai = 'Trong')
                    het_han = datetime.now() + timedelta(minutes=hold_minutes)
                    cur.execute(
                        f"""
                        UPDATE GheSuatChieu
                        SET TrangThai = N'DangGiu', ThoiGianHetHan = ?
                        WHERE MaSuatChieu = ? AND MaGheSuatChieu IN ({placeholders})
                          AND TrangThai = N'Trong'
                        """,
                        [het_han, ma_sc, *seat_ids],
                    )
                    if cur.rowcount != len(seat_ids):
                        conn.rollback()
                        return suatchieu_service_pb2.GiuGheReply(
                            thanh_cong=False,
                            thong_bao="Ghế vừa được người khác nhanh tay giữ hoặc đặt trước!",
                        )

                    conn.commit()

                    tong_tien = sum(float(r.GiaVe) for r in rows)
                    ghe_msgs = [
                        suatchieu_service_pb2.ThongTinGheGiu(
                            ma_ghe_suat_chieu=int(r.MaGheSuatChieu),
                            ma_ghe=int(r.MaGhe),
                            hang_ghe=str(r.HangGhe or ""),
                            so_ghe=int(r.SoGhe),
                            loai_ghe=str(r.LoaiGhe or "Thuong"),
                            gia_ve=float(r.GiaVe),
                            trang_thai="DangGiu",
                            thoi_gian_het_han=het_han.isoformat(),
                        )
                        for r in rows
                    ]
                    return suatchieu_service_pb2.GiuGheReply(
                        thanh_cong=True,
                        thong_bao=f"Đã khóa giữ {len(ghe_msgs)} ghế trong {hold_minutes} phút qua gRPC (UPDLOCK).",
                        tong_tien=tong_tien,
                        danh_sach_ghe=ghe_msgs,
                    )
                except pyodbc.Error as db_err:
                    conn.rollback()
                    return suatchieu_service_pb2.GiuGheReply(
                        thanh_cong=False,
                        thong_bao=f"Xung đột đồng thời khi giữ ghế, vui lòng thử chọn ghế khác ({db_err}).",
                    )

        return await asyncio.to_thread(_lock_and_hold_sync)

    async def CapNhatTrangThaiGhe(self, request, context):
        cid = request.correlation_id or "-"
        seat_ids = [int(x) for x in request.danh_sach_ma_ghe_suat_chieu]
        new_state = request.trang_thai_moi or "Trong"
        print(f"[CorrelationId={cid}] [SuatChieuGrpc] CapNhatTrangThaiGhe -> {new_state} (ghe={seat_ids})")
        if not seat_ids:
            return suatchieu_service_pb2.CapNhatTrangThaiGheReply(
                thanh_cong=True, so_ghe_cap_nhat=0, thong_bao="Không có ghế cần cập nhật."
            )

        placeholders = ",".join("?" for _ in seat_ids)
        with get_conn() as conn:
            cur = conn.cursor()
            if new_state == "GiaHan":
                new_exp = datetime.now() + timedelta(minutes=15)
                cur.execute(
                    f"""
                    UPDATE GheSuatChieu
                    SET ThoiGianHetHan = ?
                    WHERE MaGheSuatChieu IN ({placeholders}) AND TrangThai = N'DangGiu'
                    """,
                    [new_exp, *seat_ids],
                )
            else:
                cur.execute(
                    f"""
                    UPDATE GheSuatChieu
                    SET TrangThai = ?, ThoiGianHetHan = NULL
                    WHERE MaGheSuatChieu IN ({placeholders})
                    """,
                    [new_state, *seat_ids],
                )
            updated = cur.rowcount
            conn.commit()
            return suatchieu_service_pb2.CapNhatTrangThaiGheReply(
                thanh_cong=True,
                so_ghe_cap_nhat=updated,
                thong_bao=f"Đã cập nhật {updated} ghế ({new_state}) qua gRPC.",
            )

    async def LayTomTatSuatChieu(self, request, context):
        ma_sc = int(request.ma_suat_chieu)
        with get_conn() as conn:
            cur = conn.cursor()
            cur.execute(
                """
                SELECT sc.MaSuatChieu, sc.MaPhim, p.TenPhim, p.Poster,
                       sc.MaPhong, pc.TenPhong, sc.NgayChieu, sc.GioBatDau, sc.GioKetThuc
                FROM SuatChieu sc
                LEFT JOIN Phim p ON p.MaPhim = sc.MaPhim
                LEFT JOIN PhongChieu pc ON pc.MaPhong = sc.MaPhong
                WHERE sc.MaSuatChieu = ?
                """,
                (ma_sc,),
            )
            r = cur.fetchone()
            if not r:
                return suatchieu_service_pb2.TomTatSuatChieuReply(ton_tai=False)
            return suatchieu_service_pb2.TomTatSuatChieuReply(
                ton_tai=True,
                ma_suat_chieu=int(r.MaSuatChieu),
                ma_phim=int(r.MaPhim),
                ten_phim=str(r.TenPhim or ""),
                poster_phim=str(r.Poster or ""),
                ma_phong=int(r.MaPhong),
                ten_phong=str(r.TenPhong or ""),
                ngay_chieu=fmt_dt(r.NgayChieu) or "",
                gio_bat_dau=fmt_time(r.GioBatDau),
                gio_ket_thuc=fmt_time(r.GioKetThuc),
            )


@asynccontextmanager
async def lifespan(_app: FastAPI):
    global _grpc_server
    _grpc_server = grpc.aio.server()
    cinego_gateway_pb2_grpc.add_CineGoServiceNodeServicer_to_server(
        SuatChieuGatewayGrpcServicer(), _grpc_server
    )
    suatchieu_service_pb2_grpc.add_SuatChieuGrpcServicer_to_server(
        SuatChieuDomainGrpcServicer(), _grpc_server
    )
    _grpc_server.add_insecure_port(f"0.0.0.0:{GRPC_PORT}")
    await _grpc_server.start()
    print(f"[Python gRPC] DichVuQuanLySuatChieu gRPC Server listening on 0.0.0.0:{GRPC_PORT} (CineGoServiceNode + SuatChieuGrpc)")
    try:
        yield
    finally:
        if _grpc_server is not None:
            await _grpc_server.stop(2)


app = FastAPI(
    title="DichVuQuanLySuatChieu - Polyglot SOA (Python FastAPI + gRPC)",
    description="Dịch vụ SOA Quản lý Suất chiếu, Phòng chiếu CineGo và Sơ đồ Ghế ngồi (Giao tiếp gRPC HTTP/2)",
    version="3.0.0",
    lifespan=lifespan,
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

SQL_SERVER = os.getenv("SQL_SERVER", "ADMIN-PC")
SQL_DATABASE = os.getenv("SQL_DATABASE", "CSDL_DatVeXemPhim")
SQL_USER = os.getenv("SQL_USER", "")
SQL_PASSWORD = os.getenv("SQL_PASSWORD", "")
ODBC_DRIVER = os.getenv("ODBC_DRIVER", "ODBC Driver 17 for SQL Server")


def get_conn() -> pyodbc.Connection:
    conn_str = os.getenv("SQL_CONNECTION_STRING")
    if not conn_str:
        if SQL_USER:
            conn_str = (
                f"DRIVER={{{ODBC_DRIVER}}};SERVER={SQL_SERVER};DATABASE={SQL_DATABASE};"
                f"UID={SQL_USER};PWD={SQL_PASSWORD};TrustServerCertificate=yes;"
            )
        else:
            conn_str = (
                f"DRIVER={{{ODBC_DRIVER}}};SERVER={SQL_SERVER};DATABASE={SQL_DATABASE};"
                "Trusted_Connection=yes;TrustServerCertificate=yes;"
            )
    return pyodbc.connect(conn_str)


def ci_get(data: dict[str, Any], key: str, default: Any = None) -> Any:
    target = key.lower()
    for k, v in data.items():
        if k.lower() == target:
            return v
    return default


def fmt_dt(val: Any) -> Optional[str]:
    if val is None:
        return None
    if isinstance(val, datetime):
        return val.isoformat()
    if isinstance(val, date):
        return f"{val.isoformat()}T00:00:00"
    return str(val)


def fmt_time(val: Any) -> str:
    if val is None:
        return "00:00:00"
    if isinstance(val, time):
        return val.strftime("%H:%M:%S")
    s = str(val).strip()
    if "." in s:
        s = s.split(".")[0]
    if len(s) == 5:
        s += ":00"
    return s


def map_sc_row(r: Any) -> dict:
    return {
        "maSuatChieu": r.MaSuatChieu,
        "maPhim": r.MaPhim,
        "tenPhim": r.TenPhim or "",
        "posterPhim": r.Poster,
        "doTuoi": r.DoTuoi,
        "thoiLuong": int(r.ThoiLuong or 0),
        "maPhong": r.MaPhong,
        "tenPhong": r.TenPhong or "",
        "loaiPhong": r.LoaiPhong or "2D",
        "ngayChieu": fmt_dt(r.NgayChieu),
        "gioBatDau": fmt_time(r.GioBatDau),
        "gioKetThuc": fmt_time(r.GioKetThuc),
        "giaVe": float(r.GiaVe),
        "trangThai": r.TrangThai,
    }


@app.get("/")
def root():
    return {
        "service": "DichVuQuanLySuatChieu",
        "language": "Python 3.13 (FastAPI + pyodbc)",
        "port": 5053,
        "status": "Running",
        "description": "Dịch vụ SOA Quản lý Suất chiếu, Phòng chiếu CineGo (không còn RapChieu) và Sơ đồ Ghế ngồi",
        "endpoints": ["/api/QuanLySuatChieu", "/api/PhongChieu", "/api/QuanLyGhe"],
    }


# ======================== PHÒNG CHIẾU (/api/PhongChieu) ========================
@app.get("/api/PhongChieu")
def get_all_phong_chieu():
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            "SELECT MaPhong, TenPhong, LoaiPhong, SoLuongGhe, TrangThai FROM PhongChieu ORDER BY MaPhong"
        )
        return [
            {
                "maPhong": r.MaPhong,
                "tenPhong": r.TenPhong,
                "loaiPhong": r.LoaiPhong,
                "soLuongGhe": r.SoLuongGhe,
                "trangThai": bool(r.TrangThai),
            }
            for r in cur.fetchall()
        ]


@app.get("/api/PhongChieu/{ma_phong}")
def get_phong_chieu_by_id(ma_phong: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            "SELECT MaPhong, TenPhong, LoaiPhong, SoLuongGhe, TrangThai FROM PhongChieu WHERE MaPhong = ?",
            (ma_phong,),
        )
        r = cur.fetchone()
        if not r:
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy phòng chiếu #{ma_phong}."})
        return {
            "maPhong": r.MaPhong,
            "tenPhong": r.TenPhong,
            "loaiPhong": r.LoaiPhong,
            "soLuongGhe": r.SoLuongGhe,
            "trangThai": bool(r.TrangThai),
        }


# ======================== SUẤT CHIẾU (/api/QuanLySuatChieu) ========================
@app.get("/api/QuanLySuatChieu")
def get_list_suat_chieu(
    maPhim: Optional[int] = Query(default=None),
    maPhong: Optional[int] = Query(default=None),
    ngayChieu: Optional[str] = Query(default=None),
    trangThai: Optional[str] = Query(default=None),
):
    with get_conn() as conn:
        cur = conn.cursor()
        sql = """
            SELECT sc.MaSuatChieu, sc.MaPhim, p.TenPhim, p.Poster, p.DoTuoi, p.ThoiLuong,
                   sc.MaPhong, pc.TenPhong, pc.LoaiPhong,
                   sc.NgayChieu, sc.GioBatDau, sc.GioKetThuc, sc.GiaVe, sc.TrangThai
            FROM SuatChieu sc
            LEFT JOIN Phim p ON p.MaPhim = sc.MaPhim
            LEFT JOIN PhongChieu pc ON pc.MaPhong = sc.MaPhong
            WHERE 1=1
        """
        params: list[Any] = []
        if maPhim is not None:
            sql += " AND sc.MaPhim = ?"
            params.append(maPhim)
        if maPhong is not None:
            sql += " AND sc.MaPhong = ?"
            params.append(maPhong)
        if ngayChieu:
            sql += " AND sc.NgayChieu = ?"
            params.append(ngayChieu[:10])
        if trangThai:
            sql += " AND sc.TrangThai = ?"
            params.append(trangThai)
        sql += " ORDER BY sc.NgayChieu, sc.GioBatDau"
        cur.execute(sql, params)
        return [map_sc_row(r) for r in cur.fetchall()]


@app.get("/api/QuanLySuatChieu/{ma_suat_chieu}")
def get_suat_chieu_by_id(ma_suat_chieu: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            SELECT sc.MaSuatChieu, sc.MaPhim, p.TenPhim, p.Poster, p.DoTuoi, p.ThoiLuong,
                   sc.MaPhong, pc.TenPhong, pc.LoaiPhong,
                   sc.NgayChieu, sc.GioBatDau, sc.GioKetThuc, sc.GiaVe, sc.TrangThai
            FROM SuatChieu sc
            LEFT JOIN Phim p ON p.MaPhim = sc.MaPhim
            LEFT JOIN PhongChieu pc ON pc.MaPhong = sc.MaPhong
            WHERE sc.MaSuatChieu = ?
            """,
            (ma_suat_chieu,),
        )
        r = cur.fetchone()
        if not r:
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy suất chiếu #{ma_suat_chieu}."})
        return map_sc_row(r)


@app.post("/api/QuanLySuatChieu")
async def create_suat_chieu(request: Request):
    body = await request.json()
    ma_phim = int(ci_get(body, "maPhim", 0) or 0)
    ma_phong = int(ci_get(body, "maPhong", 0) or 0)
    ngay_chieu = str(ci_get(body, "ngayChieu", ""))[:10]
    gio_bd = fmt_time(ci_get(body, "gioBatDau"))
    gio_kt = fmt_time(ci_get(body, "gioKetThuc"))
    raw_gia = ci_get(body, "giaVe", 80000)
    gia_ve = float(raw_gia if raw_gia is not None else 80000)
    trang_thai = ci_get(body, "trangThai") or "DangMoBan"

    if ma_phim <= 0 or ma_phong <= 0 or gia_ve <= 0:
        return JSONResponse(
            status_code=400,
            content={
                "errorType": "BusinessError",
                "errorCode": "INVALID_SHOWTIME_DATA",
                "retryable": False,
                "message": "Thông tin suất chiếu không hợp lệ (Mã phim, mã phòng và giá vé > 0 là bắt buộc).",
            },
        )

    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            INSERT INTO SuatChieu (MaPhim, MaPhong, NgayChieu, GioBatDau, GioKetThuc, GiaVe, TrangThai)
            OUTPUT INSERTED.MaSuatChieu
            VALUES (?, ?, ?, ?, ?, ?, ?)
            """,
            (ma_phim, ma_phong, ngay_chieu, gio_bd, gio_kt, gia_ve, trang_thai),
        )
        new_sc_id = int(cur.fetchone()[0])

        # Tự động sinh sơ đồ ghế cho suất chiếu mới từ danh sách ghế vật lý của phòng
        cur.execute(
            """
            INSERT INTO GheSuatChieu (MaSuatChieu, MaGhe, GiaVe, TrangThai, ThoiGianHetHan)
            SELECT ?, g.MaGhe,
                   CASE g.LoaiGhe
                        WHEN N'VIP' THEN ? + 20000
                        WHEN N'Doi' THEN ? * 2
                        ELSE ?
                   END,
                   N'Trong', NULL
            FROM GheNgoi g
            WHERE g.MaPhong = ? AND g.TrangThai = 1
            """,
            (new_sc_id, gia_ve, gia_ve, gia_ve, ma_phong),
        )
        conn.commit()
        return JSONResponse(status_code=201, content=get_suat_chieu_by_id(new_sc_id))


@app.put("/api/QuanLySuatChieu/{ma_suat_chieu}")
async def update_suat_chieu(ma_suat_chieu: int, request: Request):
    body = await request.json()
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("SELECT 1 FROM SuatChieu WHERE MaSuatChieu = ?", (ma_suat_chieu,))
        if not cur.fetchone():
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy suất chiếu #{ma_suat_chieu}."})

        cur.execute(
            """
            UPDATE SuatChieu
            SET MaPhim = ?, MaPhong = ?, NgayChieu = ?, GioBatDau = ?, GioKetThuc = ?, GiaVe = ?, TrangThai = ?
            WHERE MaSuatChieu = ?
            """,
            (
                int(ci_get(body, "maPhim")),
                int(ci_get(body, "maPhong")),
                str(ci_get(body, "ngayChieu"))[:10],
                fmt_time(ci_get(body, "gioBatDau")),
                fmt_time(ci_get(body, "gioKetThuc")),
                float(ci_get(body, "giaVe")),
                ci_get(body, "trangThai") or "DangMoBan",
                ma_suat_chieu,
            ),
        )
        conn.commit()
        return {"message": "Cập nhật suất chiếu thành công!"}


@app.delete("/api/QuanLySuatChieu/{ma_suat_chieu}")
def delete_suat_chieu(ma_suat_chieu: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("DELETE FROM SuatChieu WHERE MaSuatChieu = ?", (ma_suat_chieu,))
        if cur.rowcount == 0:
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy suất chiếu #{ma_suat_chieu}."})
        conn.commit()
        return {"message": "Đã xóa suất chiếu thành công."}


# ======================== GHẾ NGỒI (/api/QuanLyGhe - Gộp chung) ========================
@app.get("/api/QuanLyGhe/phong/{ma_phong}")
def get_ghe_by_phong(ma_phong: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            SELECT MaGhe, MaPhong, RTRIM(HangGhe) AS HangGhe, SoGhe, LoaiGhe, TrangThai
            FROM GheNgoi
            WHERE MaPhong = ?
            ORDER BY HangGhe, SoGhe
            """,
            (ma_phong,),
        )
        return [
            {
                "maGhe": r.MaGhe,
                "maPhong": r.MaPhong,
                "hangGhe": r.HangGhe,
                "soGhe": r.SoGhe,
                "loaiGhe": r.LoaiGhe,
                "trangThai": bool(r.TrangThai),
            }
            for r in cur.fetchall()
        ]


@app.get("/api/QuanLyGhe/suat-chieu/{ma_suat_chieu}")
def get_so_do_ghe_suat_chieu(ma_suat_chieu: int):
    with get_conn() as conn:
        cur = conn.cursor()
        # Tự động giải phóng ghế giữ đã hết hạn 10 phút
        cur.execute(
            """
            UPDATE GheSuatChieu
            SET TrangThai = N'Trong', ThoiGianHetHan = NULL
            WHERE MaSuatChieu = ? AND TrangThai = N'DangGiu'
              AND ThoiGianHetHan IS NOT NULL AND ThoiGianHetHan < GETDATE()
            """,
            (ma_suat_chieu,),
        )
        conn.commit()

        cur.execute(
            """
            SELECT gsc.MaGheSuatChieu, gsc.MaSuatChieu, gsc.MaGhe,
                   RTRIM(g.HangGhe) AS HangGhe, g.SoGhe, g.LoaiGhe,
                   gsc.GiaVe, gsc.TrangThai, gsc.ThoiGianHetHan
            FROM GheSuatChieu gsc
            JOIN GheNgoi g ON g.MaGhe = gsc.MaGhe
            WHERE gsc.MaSuatChieu = ?
            ORDER BY g.HangGhe, g.SoGhe
            """,
            (ma_suat_chieu,),
        )
        rows = cur.fetchall()
        seats = [
            {
                "maGheSuatChieu": r.MaGheSuatChieu,
                "maSuatChieu": r.MaSuatChieu,
                "maGhe": r.MaGhe,
                "hangGhe": r.HangGhe,
                "soGhe": r.SoGhe,
                "loaiGhe": r.LoaiGhe,
                "giaVe": float(r.GiaVe),
                "trangThai": r.TrangThai,
                "thoiGianHetHan": fmt_dt(r.ThoiGianHetHan),
            }
            for r in rows
        ]
        return {
            "maSuatChieu": ma_suat_chieu,
            "tongSoGhe": len(seats),
            "soGheTrong": sum(1 for s in seats if s["trangThai"] == "Trong"),
            "soGheDangGiu": sum(1 for s in seats if s["trangThai"] == "DangGiu"),
            "soGheDaDat": sum(1 for s in seats if s["trangThai"] == "DaDat"),
            "danhSachGhe": seats,
        }


if __name__ == "__main__":
    host = os.getenv("HOST", "0.0.0.0")
    port = int(os.getenv("PORT", "5053"))
    uvicorn.run(app, host=host, port=port)
