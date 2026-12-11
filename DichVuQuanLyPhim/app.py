import os
from contextlib import asynccontextmanager
from datetime import date, datetime
from typing import Any, Optional
import grpc
import httpx
import pyodbc
import uvicorn
from fastapi import FastAPI, HTTPException, Query, Request
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse

import cinego_gateway_pb2
import cinego_gateway_pb2_grpc

GRPC_PORT = int(os.getenv("GRPC_PORT", "6081"))
_grpc_server: Optional[grpc.aio.Server] = None


class PhimGatewayGrpcServicer(cinego_gateway_pb2_grpc.CineGoServiceNodeServicer):
    async def CheckHealth(self, request, context):
        return cinego_gateway_pb2.HealthCheckReply(
            service_name="DichVuQuanLyPhim",
            language="Python (FastAPI + gRPC Server)",
            protocol="gRPC (HTTP/2 + Protobuf)",
            grpc_port=GRPC_PORT,
            status="Running",
            timestamp=datetime.now().isoformat(),
        )

    async def InvokeOperation(self, request, context):
        cid = request.correlation_id or f"CID-PY-{int(datetime.now().timestamp())}"
        print(f"[CorrelationId={cid}] [DichVuQuanLyPhim] gRPC {request.method} {request.path}")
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


@asynccontextmanager
async def lifespan(_app: FastAPI):
    global _grpc_server
    _grpc_server = grpc.aio.server()
    cinego_gateway_pb2_grpc.add_CineGoServiceNodeServicer_to_server(
        PhimGatewayGrpcServicer(), _grpc_server
    )
    _grpc_server.add_insecure_port(f"0.0.0.0:{GRPC_PORT}")
    await _grpc_server.start()
    print(f"[Python gRPC] DichVuQuanLyPhim gRPC Server listening on 0.0.0.0:{GRPC_PORT} (HTTP/2 + Protobuf)")
    try:
        yield
    finally:
        if _grpc_server is not None:
            await _grpc_server.stop(2)


app = FastAPI(
    title="DichVuQuanLyPhim - Polyglot SOA (Python FastAPI + gRPC)",
    description="Dịch vụ SOA Quản lý Danh mục Phim, Thể loại và Đánh giá phim (Giao tiếp gRPC HTTP/2)",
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


def parse_date(val: Any) -> Optional[str]:
    if val is None or val == "":
        return None
    s = str(val).strip()
    return s[:10] if len(s) >= 10 else s


def fmt_dt(val: Any) -> Optional[str]:
    if val is None:
        return None
    if isinstance(val, datetime):
        return val.isoformat()
    if isinstance(val, date):
        return f"{val.isoformat()}T00:00:00"
    return str(val)


def fetch_phims(conn: pyodbc.Connection, trang_thai: Optional[str] = None, ma_phim: Optional[int] = None) -> list[dict]:
    cur = conn.cursor()
    sql = """
        SELECT MaPhim, TenPhim, MoTa, DaoDien, DienVien, ThoiLuong,
               NgayKhoiChieu, NgayKetThuc, QuocGia, DoTuoi, Poster, Trailer, TrangThai
        FROM Phim
        WHERE 1=1
    """
    params: list[Any] = []
    if trang_thai:
        sql += " AND TrangThai = ?"
        params.append(trang_thai)
    if ma_phim is not None:
        sql += " AND MaPhim = ?"
        params.append(ma_phim)
    sql += " ORDER BY MaPhim DESC"

    cur.execute(sql, params)
    rows = cur.fetchall()
    if not rows:
        return []

    phim_ids = [r.MaPhim for r in rows]
    placeholders = ",".join("?" for _ in phim_ids)
    cur.execute(
        f"""
        SELECT pt.MaPhim, tl.MaTheLoai, tl.TenTheLoai
        FROM Phim_TheLoai pt
        JOIN TheLoai tl ON tl.MaTheLoai = pt.MaTheLoai
        WHERE pt.MaPhim IN ({placeholders})
        ORDER BY tl.TenTheLoai
        """,
        phim_ids,
    )
    genre_map: dict[int, list[dict]] = {pid: [] for pid in phim_ids}
    for gr in cur.fetchall():
        genre_map[gr.MaPhim].append({"maTheLoai": gr.MaTheLoai, "tenTheLoai": gr.TenTheLoai})

    result = []
    for r in rows:
        g_objs = genre_map.get(r.MaPhim, [])
        result.append(
            {
                "maPhim": r.MaPhim,
                "tenPhim": r.TenPhim,
                "moTa": r.MoTa,
                "daoDien": r.DaoDien,
                "dienVien": r.DienVien,
                "thoiLuong": r.ThoiLuong,
                "ngayKhoiChieu": fmt_dt(r.NgayKhoiChieu),
                "ngayKetThuc": fmt_dt(r.NgayKetThuc),
                "quocGia": r.QuocGia,
                "doTuoi": r.DoTuoi,
                "poster": r.Poster,
                "trailer": r.Trailer,
                "trangThai": r.TrangThai,
                "theLoai": [g["tenTheLoai"] for g in g_objs],
                "theLoais": g_objs,
            }
        )
    return result


@app.get("/")
def root():
    return {
        "service": "DichVuQuanLyPhim",
        "language": "Python 3.13 (FastAPI + pyodbc)",
        "port": 5081,
        "status": "Running",
        "description": "Dịch vụ SOA Quản lý Phim, Thể loại và Đánh giá 5 sao",
        "endpoints": ["/api/QuanLyPhim", "/api/QuanLyPhim/the-loai", "/api/DanhGiaPhim"],
    }


# ======================== THỂ LOẠI (/api/QuanLyPhim/the-loai) ========================
@app.get("/api/QuanLyPhim/the-loai")
def get_all_the_loai():
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            SELECT tl.MaTheLoai, tl.TenTheLoai, COUNT(pt.MaPhim) AS SoLuongPhim
            FROM TheLoai tl
            LEFT JOIN Phim_TheLoai pt ON pt.MaTheLoai = tl.MaTheLoai
            GROUP BY tl.MaTheLoai, tl.TenTheLoai
            ORDER BY tl.TenTheLoai
            """
        )
        return [
            {"maTheLoai": r.MaTheLoai, "tenTheLoai": r.TenTheLoai, "soLuongPhim": r.SoLuongPhim}
            for r in cur.fetchall()
        ]


@app.get("/api/QuanLyPhim/the-loai/{ma_the_loai}")
def get_the_loai_by_id(ma_the_loai: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            SELECT tl.MaTheLoai, tl.TenTheLoai, COUNT(pt.MaPhim) AS SoLuongPhim
            FROM TheLoai tl
            LEFT JOIN Phim_TheLoai pt ON pt.MaTheLoai = tl.MaTheLoai
            WHERE tl.MaTheLoai = ?
            GROUP BY tl.MaTheLoai, tl.TenTheLoai
            """,
            (ma_the_loai,),
        )
        r = cur.fetchone()
        if not r:
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy thể loại #{ma_the_loai}."})
        return {"maTheLoai": r.MaTheLoai, "tenTheLoai": r.TenTheLoai, "soLuongPhim": r.SoLuongPhim}


@app.post("/api/QuanLyPhim/the-loai")
async def create_the_loai(request: Request):
    body = await request.json()
    ten = (ci_get(body, "tenTheLoai") or "").strip()
    if not ten:
        return JSONResponse(status_code=400, content={"message": "Tên thể loại không được để trống."})

    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("SELECT 1 FROM TheLoai WHERE TenTheLoai = ?", (ten,))
        if cur.fetchone():
            return JSONResponse(status_code=400, content={"message": f"Thể loại '{ten}' đã tồn tại."})
        cur.execute("INSERT INTO TheLoai (TenTheLoai) OUTPUT INSERTED.MaTheLoai VALUES (?)", (ten,))
        new_id = int(cur.fetchone()[0])
        conn.commit()
        return JSONResponse(
            status_code=201,
            content={"maTheLoai": new_id, "tenTheLoai": ten, "soLuongPhim": 0},
        )


@app.put("/api/QuanLyPhim/the-loai/{ma_the_loai}")
async def update_the_loai(ma_the_loai: int, request: Request):
    body = await request.json()
    ten = (ci_get(body, "tenTheLoai") or "").strip()
    if not ten:
        return JSONResponse(status_code=400, content={"message": "Tên thể loại không được để trống."})

    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("SELECT 1 FROM TheLoai WHERE MaTheLoai = ?", (ma_the_loai,))
        if not cur.fetchone():
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy thể loại #{ma_the_loai}."})
        cur.execute("SELECT 1 FROM TheLoai WHERE TenTheLoai = ? AND MaTheLoai <> ?", (ten, ma_the_loai))
        if cur.fetchone():
            return JSONResponse(status_code=400, content={"message": f"Thể loại '{ten}' đã tồn tại."})
        cur.execute("UPDATE TheLoai SET TenTheLoai = ? WHERE MaTheLoai = ?", (ten, ma_the_loai))
        conn.commit()
        return {"message": "Cập nhật thể loại thành công!"}


@app.delete("/api/QuanLyPhim/the-loai/{ma_the_loai}")
def delete_the_loai(ma_the_loai: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("SELECT 1 FROM TheLoai WHERE MaTheLoai = ?", (ma_the_loai,))
        if not cur.fetchone():
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy thể loại #{ma_the_loai}."})
        cur.execute("DELETE FROM Phim_TheLoai WHERE MaTheLoai = ?", (ma_the_loai,))
        cur.execute("DELETE FROM TheLoai WHERE MaTheLoai = ?", (ma_the_loai,))
        conn.commit()
        return {"message": "Đã xóa thể loại thành công."}


# ======================== PHIM (/api/QuanLyPhim) ========================
@app.get("/api/QuanLyPhim")
def get_all_phim(trangThai: Optional[str] = Query(default=None)):
    with get_conn() as conn:
        return fetch_phims(conn, trang_thai=trangThai)


@app.get("/api/QuanLyPhim/{ma_phim}")
def get_phim_by_id(ma_phim: int):
    with get_conn() as conn:
        items = fetch_phims(conn, ma_phim=ma_phim)
        if not items:
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy phim có mã {ma_phim}."})
        return items[0]


@app.post("/api/QuanLyPhim")
async def create_phim(request: Request):
    body = await request.json()
    ten_phim = (ci_get(body, "tenPhim") or "").strip()
    if not ten_phim:
        return JSONResponse(status_code=400, content={"message": "Tên phim không được để trống."})

    thoi_luong = int(ci_get(body, "thoiLuong", 90) or 90)
    trang_thai = ci_get(body, "trangThai") or "SapChieu"
    the_loai_ids = ci_get(body, "theLoaiIds") or ci_get(body, "maTheLoais") or []

    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            INSERT INTO Phim (TenPhim, MoTa, DaoDien, DienVien, ThoiLuong,
                              NgayKhoiChieu, NgayKetThuc, QuocGia, DoTuoi, Poster, Trailer, TrangThai)
            OUTPUT INSERTED.MaPhim
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
            """,
            (
                ten_phim,
                ci_get(body, "moTa"),
                ci_get(body, "daoDien"),
                ci_get(body, "dienVien"),
                thoi_luong,
                parse_date(ci_get(body, "ngayKhoiChieu")),
                parse_date(ci_get(body, "ngayKetThuc")),
                ci_get(body, "quocGia"),
                ci_get(body, "doTuoi"),
                ci_get(body, "poster"),
                ci_get(body, "trailer"),
                trang_thai,
            ),
        )
        new_id = int(cur.fetchone()[0])
        for gid in set(int(x) for x in the_loai_ids if x is not None):
            cur.execute("INSERT INTO Phim_TheLoai (MaPhim, MaTheLoai) VALUES (?, ?)", (new_id, gid))
        conn.commit()
        created = fetch_phims(conn, ma_phim=new_id)[0]
        return JSONResponse(status_code=201, content=created)


@app.put("/api/QuanLyPhim/{ma_phim}")
async def update_phim(ma_phim: int, request: Request):
    body = await request.json()
    ten_phim = (ci_get(body, "tenPhim") or "").strip()
    if not ten_phim:
        return JSONResponse(status_code=400, content={"message": "Tên phim không được để trống."})

    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("SELECT 1 FROM Phim WHERE MaPhim = ?", (ma_phim,))
        if not cur.fetchone():
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy phim có mã {ma_phim}."})

        cur.execute(
            """
            UPDATE Phim
            SET TenPhim = ?, MoTa = ?, DaoDien = ?, DienVien = ?, ThoiLuong = ?,
                NgayKhoiChieu = ?, NgayKetThuc = ?, QuocGia = ?, DoTuoi = ?,
                Poster = ?, Trailer = ?, TrangThai = ?
            WHERE MaPhim = ?
            """,
            (
                ten_phim,
                ci_get(body, "moTa"),
                ci_get(body, "daoDien"),
                ci_get(body, "dienVien"),
                int(ci_get(body, "thoiLuong", 90) or 90),
                parse_date(ci_get(body, "ngayKhoiChieu")),
                parse_date(ci_get(body, "ngayKetThuc")),
                ci_get(body, "quocGia"),
                ci_get(body, "doTuoi"),
                ci_get(body, "poster"),
                ci_get(body, "trailer"),
                ci_get(body, "trangThai") or "SapChieu",
                ma_phim,
            ),
        )

        the_loai_ids = ci_get(body, "theLoaiIds")
        if the_loai_ids is None:
            the_loai_ids = ci_get(body, "maTheLoais")
        if the_loai_ids is not None:
            cur.execute("DELETE FROM Phim_TheLoai WHERE MaPhim = ?", (ma_phim,))
            for gid in set(int(x) for x in the_loai_ids if x is not None):
                cur.execute("INSERT INTO Phim_TheLoai (MaPhim, MaTheLoai) VALUES (?, ?)", (ma_phim, gid))

        conn.commit()
        return {"message": "Cập nhật thông tin phim thành công!"}


@app.patch("/api/QuanLyPhim/{ma_phim}/trang-thai")
async def patch_phim_status(ma_phim: int, request: Request):
    body = await request.json()
    trang_thai = ci_get(body, "trangThai") if isinstance(body, dict) else str(body)
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("UPDATE Phim SET TrangThai = ? WHERE MaPhim = ?", (trang_thai, ma_phim))
        if cur.rowcount == 0:
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy phim có mã {ma_phim}."})
        conn.commit()
        return {"message": f"Đã chuyển trạng thái phim thành '{trang_thai}'."}


@app.delete("/api/QuanLyPhim/{ma_phim}")
def delete_phim(ma_phim: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("SELECT 1 FROM Phim WHERE MaPhim = ?", (ma_phim,))
        if not cur.fetchone():
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy phim có mã {ma_phim}."})

        cur.execute(
            """
            SELECT 1 FROM DatVe dv
            JOIN SuatChieu sc ON sc.MaSuatChieu = dv.MaSuatChieu
            WHERE sc.MaPhim = ?
            """,
            (ma_phim,),
        )
        if cur.fetchone():
            cur.execute("UPDATE Phim SET TrangThai = N'NgungChieu' WHERE MaPhim = ?", (ma_phim,))
            conn.commit()
            return {"message": "Phim đã có giao dịch đặt vé nên được chuyển sang trạng thái Ngừng chiếu."}

        cur.execute("DELETE FROM SuatChieu WHERE MaPhim = ?", (ma_phim,))
        cur.execute("DELETE FROM DanhGiaPhim WHERE MaPhim = ?", (ma_phim,))
        cur.execute("DELETE FROM Phim_TheLoai WHERE MaPhim = ?", (ma_phim,))
        cur.execute("DELETE FROM Phim WHERE MaPhim = ?", (ma_phim,))
        conn.commit()
        return {"message": "Đã xóa phim thành công."}


# ======================== ĐÁNH GIÁ PHIM (/api/DanhGiaPhim - Gộp chung) ========================
def map_review_row(r: Any) -> dict:
    return {
        "maDanhGia": r.MaDanhGia,
        "maNguoiDung": r.MaNguoiDung,
        "tenNguoiDung": r.HoTen or "Khách hàng",
        "emailNguoiDung": r.Email or "",
        "maPhim": r.MaPhim,
        "tenPhim": r.TenPhim or "",
        "soSao": r.SoSao,
        "binhLuan": r.BinhLuan,
        "ngayDanhGia": fmt_dt(r.NgayDanhGia),
    }


@app.get("/api/DanhGiaPhim")
def get_all_danh_gia(soSao: Optional[int] = None, maPhim: Optional[int] = None):
    with get_conn() as conn:
        cur = conn.cursor()
        sql = """
            SELECT dg.MaDanhGia, dg.MaNguoiDung, nd.HoTen, nd.Email,
                   dg.MaPhim, p.TenPhim, dg.SoSao, dg.BinhLuan, dg.NgayDanhGia
            FROM DanhGiaPhim dg
            LEFT JOIN NguoiDung nd ON nd.MaNguoiDung = dg.MaNguoiDung
            LEFT JOIN Phim p ON p.MaPhim = dg.MaPhim
            WHERE 1=1
        """
        params: list[Any] = []
        if soSao is not None:
            sql += " AND dg.SoSao = ?"
            params.append(soSao)
        if maPhim is not None:
            sql += " AND dg.MaPhim = ?"
            params.append(maPhim)
        sql += " ORDER BY dg.NgayDanhGia DESC"
        cur.execute(sql, params)
        return [map_review_row(r) for r in cur.fetchall()]


@app.get("/api/DanhGiaPhim/phim/{ma_phim}/thong-ke")
def get_thong_ke_phim(ma_phim: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("SELECT SoSao FROM DanhGiaPhim WHERE MaPhim = ?", (ma_phim,))
        stars = [int(r.SoSao) for r in cur.fetchall()]
        total = len(stars)
        avg = round(sum(stars) / total, 1) if total > 0 else 0.0
        return {
            "maPhim": ma_phim,
            "tongSoDanhGia": total,
            "diemTrungBinh": avg,
            "soSao5": stars.count(5),
            "soSao4": stars.count(4),
            "soSao3": stars.count(3),
            "soSao2": stars.count(2),
            "soSao1": stars.count(1),
        }


@app.get("/api/DanhGiaPhim/phim/{ma_phim}")
def get_danh_gia_by_phim(ma_phim: int):
    return get_all_danh_gia(maPhim=ma_phim)


@app.get("/api/DanhGiaPhim/nguoidung/{ma_nguoi_dung}")
def get_danh_gia_by_user(ma_nguoi_dung: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            SELECT dg.MaDanhGia, dg.MaNguoiDung, nd.HoTen, nd.Email,
                   dg.MaPhim, p.TenPhim, dg.SoSao, dg.BinhLuan, dg.NgayDanhGia
            FROM DanhGiaPhim dg
            LEFT JOIN NguoiDung nd ON nd.MaNguoiDung = dg.MaNguoiDung
            LEFT JOIN Phim p ON p.MaPhim = dg.MaPhim
            WHERE dg.MaNguoiDung = ?
            ORDER BY dg.NgayDanhGia DESC
            """,
            (ma_nguoi_dung,),
        )
        return [map_review_row(r) for r in cur.fetchall()]


@app.get("/api/DanhGiaPhim/{ma_danh_gia}")
def get_danh_gia_by_id(ma_danh_gia: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            SELECT dg.MaDanhGia, dg.MaNguoiDung, nd.HoTen, nd.Email,
                   dg.MaPhim, p.TenPhim, dg.SoSao, dg.BinhLuan, dg.NgayDanhGia
            FROM DanhGiaPhim dg
            LEFT JOIN NguoiDung nd ON nd.MaNguoiDung = dg.MaNguoiDung
            LEFT JOIN Phim p ON p.MaPhim = dg.MaPhim
            WHERE dg.MaDanhGia = ?
            """,
            (ma_danh_gia,),
        )
        r = cur.fetchone()
        if not r:
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy đánh giá #{ma_danh_gia}"})
        return map_review_row(r)


@app.post("/api/DanhGiaPhim")
async def upsert_danh_gia(request: Request):
    body = await request.json()
    ma_nd = int(ci_get(body, "maNguoiDung", 0) or 0)
    ma_phim = int(ci_get(body, "maPhim", 0) or 0)
    so_sao = int(ci_get(body, "soSao", 5) or 5)
    binh_luan = ci_get(body, "binhLuan")

    if ma_nd <= 0 or ma_phim <= 0 or not (1 <= so_sao <= 5):
        return JSONResponse(
            status_code=400,
            content={
                "success": False,
                "errorType": "BusinessError",
                "errorCode": "INVALID_RATING_RANGE",
                "retryable": False,
                "message": "Số sao đánh giá phải nằm trong khoảng từ 1 đến 5 sao.",
            },
        )

    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute(
            "SELECT MaDanhGia FROM DanhGiaPhim WHERE MaNguoiDung = ? AND MaPhim = ?",
            (ma_nd, ma_phim),
        )
        existing = cur.fetchone()
        if existing:
            dg_id = int(existing[0])
            cur.execute(
                "UPDATE DanhGiaPhim SET SoSao = ?, BinhLuan = ?, NgayDanhGia = GETDATE() WHERE MaDanhGia = ?",
                (so_sao, binh_luan, dg_id),
            )
        else:
            cur.execute(
                """
                INSERT INTO DanhGiaPhim (MaNguoiDung, MaPhim, SoSao, BinhLuan, NgayDanhGia)
                OUTPUT INSERTED.MaDanhGia
                VALUES (?, ?, ?, ?, GETDATE())
                """,
                (ma_nd, ma_phim, so_sao, binh_luan),
            )
            dg_id = int(cur.fetchone()[0])
        conn.commit()
        item = get_danh_gia_by_id(dg_id)
        return {"success": True, "message": "Đánh giá phim thành công!", "data": item}


@app.delete("/api/DanhGiaPhim/{ma_danh_gia}")
def delete_danh_gia(ma_danh_gia: int):
    with get_conn() as conn:
        cur = conn.cursor()
        cur.execute("DELETE FROM DanhGiaPhim WHERE MaDanhGia = ?", (ma_danh_gia,))
        if cur.rowcount == 0:
            return JSONResponse(status_code=404, content={"message": f"Không tìm thấy đánh giá #{ma_danh_gia}"})
        conn.commit()
        return {"success": True, "message": "Đã xóa đánh giá thành công"}


if __name__ == "__main__":
    host = os.getenv("HOST", "0.0.0.0")
    port = int(os.getenv("PORT", "5081"))
    uvicorn.run(app, host=host, port=port)
