-- =========================================================================
-- KỊCH BẢN KHỞI TẠO CƠ SỞ DỮ LIỆU CHUẨN HÓA (SOA - RẠP DUY NHẤT CINEGO)
-- Đã loại bỏ bảng dư thừa RapChieu và khóa ngoại MaRap khỏi PhongChieu
-- =========================================================================

USE master;
GO

IF DB_ID(N'CSDL_DatVeXemPhim') IS NOT NULL
BEGIN
    ALTER DATABASE CSDL_DatVeXemPhim SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE CSDL_DatVeXemPhim;
END
GO

CREATE DATABASE CSDL_DatVeXemPhim;
GO

USE CSDL_DatVeXemPhim;
GO

-- Dọn sạch các bảng mẫu thừa kế từ model database của máy (nếu có)
DROP TABLE IF EXISTS DIEMHP;
DROP TABLE IF EXISTS SINHVIEN;
DROP TABLE IF EXISTS DMHOCPHAN;
DROP TABLE IF EXISTS DMLOP;
GO

-- Cấu hình tài khoản SQL Server cho các dịch vụ đa ngôn ngữ (C# / Python / Node.js)
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'cinego_app')
BEGIN
    CREATE LOGIN [cinego_app] WITH PASSWORD = N'CineGo@2026!', CHECK_POLICY = OFF, CHECK_EXPIRATION = OFF;
END
ELSE
BEGIN
    ALTER LOGIN [cinego_app] WITH PASSWORD = N'CineGo@2026!', CHECK_POLICY = OFF, CHECK_EXPIRATION = OFF;
    ALTER LOGIN [cinego_app] ENABLE;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'cinego_app')
BEGIN
    CREATE USER [cinego_app] FOR LOGIN [cinego_app];
END
ALTER ROLE db_owner ADD MEMBER [cinego_app];
GO

-- 1. Dịch vụ Quản lý Người dùng (C# ASP.NET Core)
CREATE TABLE NguoiDung (
    MaNguoiDung INT IDENTITY(1,1) PRIMARY KEY,
    HoTen NVARCHAR(100) NOT NULL,
    Email VARCHAR(150) NOT NULL UNIQUE,
    MatKhau VARCHAR(255) NOT NULL,
    SoDienThoai VARCHAR(15),
    VaiTro NVARCHAR(30) NOT NULL DEFAULT N'KhachHang',
    NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
    TrangThai BIT NOT NULL DEFAULT 1,
    CHECK (VaiTro IN (N'QuanTri', N'NhanVien', N'KhachHang'))
);

-- 2. Dịch vụ Quản lý Phim & Đánh giá (Python FastAPI)
CREATE TABLE TheLoai (
    MaTheLoai INT IDENTITY(1,1) PRIMARY KEY,
    TenTheLoai NVARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE Phim (
    MaPhim INT IDENTITY(1,1) PRIMARY KEY,
    TenPhim NVARCHAR(200) NOT NULL,
    MoTa NVARCHAR(MAX),
    DaoDien NVARCHAR(150),
    DienVien NVARCHAR(MAX),
    ThoiLuong INT NOT NULL CHECK (ThoiLuong > 0),
    NgayKhoiChieu DATE,
    NgayKetThuc DATE,
    QuocGia NVARCHAR(100),
    DoTuoi NVARCHAR(20),
    Poster NVARCHAR(500),
    Trailer NVARCHAR(500),
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'SapChieu',
    CHECK (TrangThai IN (N'DangChieu', N'SapChieu', N'NgungChieu'))
);

CREATE TABLE Phim_TheLoai (
    MaPhim INT NOT NULL,
    MaTheLoai INT NOT NULL,
    PRIMARY KEY (MaPhim, MaTheLoai),
    FOREIGN KEY (MaPhim) REFERENCES Phim(MaPhim) ON DELETE CASCADE,
    FOREIGN KEY (MaTheLoai) REFERENCES TheLoai(MaTheLoai) ON DELETE CASCADE
);

CREATE TABLE DanhGiaPhim (
    MaDanhGia INT IDENTITY(1,1) PRIMARY KEY,
    MaNguoiDung INT NOT NULL,
    MaPhim INT NOT NULL,
    SoSao INT NOT NULL CHECK (SoSao BETWEEN 1 AND 5),
    BinhLuan NVARCHAR(1000),
    NgayDanhGia DATETIME NOT NULL DEFAULT GETDATE(),
    FOREIGN KEY (MaNguoiDung) REFERENCES NguoiDung(MaNguoiDung) ON DELETE CASCADE,
    FOREIGN KEY (MaPhim) REFERENCES Phim(MaPhim) ON DELETE CASCADE,
    UNIQUE (MaNguoiDung, MaPhim)
);

-- 3. Dịch vụ Quản lý Suất chiếu, Phòng chiếu & Ghế ngồi (Python FastAPI)
-- Không còn bảng RapChieu vì hệ thống vận hành cho 1 rạp duy nhất (CineGo)
CREATE TABLE PhongChieu (
    MaPhong INT IDENTITY(1,1) PRIMARY KEY,
    TenPhong NVARCHAR(100) NOT NULL UNIQUE,
    LoaiPhong NVARCHAR(50) NOT NULL DEFAULT N'2D',
    SoLuongGhe INT NOT NULL CHECK (SoLuongGhe > 0),
    TrangThai BIT NOT NULL DEFAULT 1
);

CREATE TABLE GheNgoi (
    MaGhe INT IDENTITY(1,1) PRIMARY KEY,
    MaPhong INT NOT NULL,
    HangGhe VARCHAR(2) NOT NULL,
    SoGhe INT NOT NULL CHECK (SoGhe > 0),
    LoaiGhe NVARCHAR(30) NOT NULL DEFAULT N'Thuong',
    TrangThai BIT NOT NULL DEFAULT 1,
    FOREIGN KEY (MaPhong) REFERENCES PhongChieu(MaPhong) ON DELETE CASCADE,
    UNIQUE (MaPhong, HangGhe, SoGhe),
    CHECK (LoaiGhe IN (N'Thuong', N'VIP', N'Doi'))
);

CREATE TABLE SuatChieu (
    MaSuatChieu INT IDENTITY(1,1) PRIMARY KEY,
    MaPhim INT NOT NULL,
    MaPhong INT NOT NULL,
    NgayChieu DATE NOT NULL,
    GioBatDau TIME NOT NULL,
    GioKetThuc TIME NOT NULL,
    GiaVe DECIMAL(12,2) NOT NULL CHECK (GiaVe >= 0),
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'DangMoBan',
    FOREIGN KEY (MaPhim) REFERENCES Phim(MaPhim),
    FOREIGN KEY (MaPhong) REFERENCES PhongChieu(MaPhong),
    CHECK (GioKetThuc > GioBatDau),
    CHECK (TrangThai IN (N'DangMoBan', N'HetVe', N'DaChieu', N'Huy'))
);

CREATE TABLE GheSuatChieu (
    MaGheSuatChieu INT IDENTITY(1,1) PRIMARY KEY,
    MaSuatChieu INT NOT NULL,
    MaGhe INT NOT NULL,
    GiaVe DECIMAL(12,2) NOT NULL CHECK (GiaVe >= 0),
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'Trong',
    ThoiGianHetHan DATETIME NULL,
    FOREIGN KEY (MaSuatChieu) REFERENCES SuatChieu(MaSuatChieu) ON DELETE CASCADE,
    FOREIGN KEY (MaGhe) REFERENCES GheNgoi(MaGhe),
    UNIQUE (MaSuatChieu, MaGhe),
    CHECK (TrangThai IN (N'Trong', N'DangGiu', N'DaDat'))
);

-- 4. Dịch vụ Đặt vé & Vé điện tử (C# ASP.NET Core)
CREATE TABLE DatVe (
    MaDatVe INT IDENTITY(1,1) PRIMARY KEY,
    MaNguoiDung INT NOT NULL,
    MaSuatChieu INT NOT NULL,
    NgayDat DATETIME NOT NULL DEFAULT GETDATE(),
    TongTien DECIMAL(12,2) NOT NULL CHECK (TongTien >= 0),
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'ChoThanhToan',
    FOREIGN KEY (MaNguoiDung) REFERENCES NguoiDung(MaNguoiDung),
    FOREIGN KEY (MaSuatChieu) REFERENCES SuatChieu(MaSuatChieu),
    CHECK (TrangThai IN (N'ChoThanhToan', N'DaThanhToan', N'DaHuy', N'HetHan'))
);

CREATE TABLE ChiTietDatVe (
    MaChiTiet INT IDENTITY(1,1) PRIMARY KEY,
    MaDatVe INT NOT NULL,
    MaGheSuatChieu INT NOT NULL,
    DonGia DECIMAL(12,2) NOT NULL CHECK (DonGia >= 0),
    FOREIGN KEY (MaDatVe) REFERENCES DatVe(MaDatVe) ON DELETE CASCADE,
    FOREIGN KEY (MaGheSuatChieu) REFERENCES GheSuatChieu(MaGheSuatChieu)
);

CREATE TABLE VeDienTu (
    MaVe INT IDENTITY(1,1) PRIMARY KEY,
    MaChiTiet INT NOT NULL UNIQUE,
    MaQR VARCHAR(200) NOT NULL UNIQUE,
    NgayPhatHanh DATETIME NOT NULL DEFAULT GETDATE(),
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'ChuaSuDung',
    NgaySuDung DATETIME NULL,
    FOREIGN KEY (MaChiTiet) REFERENCES ChiTietDatVe(MaChiTiet) ON DELETE CASCADE,
    CHECK (TrangThai IN (N'ChuaSuDung', N'DaSuDung', N'DaHuy'))
);

-- 5. Dịch vụ Thanh toán (Node.js Express)
CREATE TABLE ThanhToan (
    MaThanhToan INT IDENTITY(1,1) PRIMARY KEY,
    MaDatVe INT NOT NULL,
    PhuongThuc NVARCHAR(50) NOT NULL,
    MaGiaoDich VARCHAR(150),
    SoTien DECIMAL(12,2) NOT NULL CHECK (SoTien >= 0),
    NgayThanhToan DATETIME NOT NULL DEFAULT GETDATE(),
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'ChoXuLy',
    FOREIGN KEY (MaDatVe) REFERENCES DatVe(MaDatVe),
    CHECK (TrangThai IN (N'ChoXuLy', N'ThanhCong', N'ThatBai', N'HoanTien'))
);

-- 6. Dịch vụ Thông báo (Node.js Express)
CREATE TABLE ThongBao (
    MaThongBao INT IDENTITY(1,1) PRIMARY KEY,
    MaNguoiDung INT NOT NULL,
    TieuDe NVARCHAR(200) NOT NULL,
    NoiDung NVARCHAR(MAX),
    NgayGui DATETIME NOT NULL DEFAULT GETDATE(),
    DaDoc BIT NOT NULL DEFAULT 0,
    FOREIGN KEY (MaNguoiDung) REFERENCES NguoiDung(MaNguoiDung) ON DELETE CASCADE
);
GO
