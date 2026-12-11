using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiaoDienKhachHang.Models
{
    /// <summary>
    /// Hằng số cấu hình cho Rạp Chiếu Phim duy nhất của hệ thống (đã loại bỏ bảng RapChieu dư thừa)
    /// </summary>
    public static class ThongTinRapCineGo
    {
        public const string TenRap = "Rạp Chiếu Phim CineGo";
        public const string DiaChi = "Tầng 3, TTTM Golden West, Số 2 Lê Văn Thiêm, Thanh Xuân, Hà Nội";
        public const string Hotline = "1900 6868";
    }

    public class NguoiDung
    {
        public int MaNguoiDung { get; set; }
        [Required, MaxLength(100)]
        public string HoTen { get; set; } = string.Empty;
        [Required, MaxLength(150), EmailAddress]
        public string Email { get; set; } = string.Empty;
        [Required, MaxLength(255)]
        public string MatKhau { get; set; } = string.Empty;
        [MaxLength(15)]
        public string? SoDienThoai { get; set; }
        [Required, MaxLength(30)]
        public string VaiTro { get; set; } = "KhachHang";
        public DateTime NgayTao { get; set; } = DateTime.Now;
        public bool TrangThai { get; set; } = true;
        [NotMapped]
        public string? AccessToken { get; set; }
    }

    public class Phim
    {
        public int MaPhim { get; set; }
        [Required, MaxLength(200)]
        public string TenPhim { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        [MaxLength(150)]
        public string? DaoDien { get; set; }
        public string? DienVien { get; set; }
        public int ThoiLuong { get; set; }
        public DateTime? NgayKhoiChieu { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        [MaxLength(100)]
        public string? QuocGia { get; set; }
        [MaxLength(20)]
        public string? DoTuoi { get; set; }
        [MaxLength(500)]
        public string? Poster { get; set; }
        [MaxLength(500)]
        public string? Trailer { get; set; }
        [MaxLength(30)]
        public string TrangThai { get; set; } = "SapChieu";

        public virtual ICollection<PhimTheLoai> PhimTheLoais { get; set; } = new List<PhimTheLoai>();
        public virtual ICollection<SuatChieu> SuatChieus { get; set; } = new List<SuatChieu>();
    }

    public class TheLoai
    {
        public int MaTheLoai { get; set; }
        [Required, MaxLength(100)]
        public string TenTheLoai { get; set; } = string.Empty;
        public virtual ICollection<PhimTheLoai> PhimTheLoais { get; set; } = new List<PhimTheLoai>();
    }

    public class PhimTheLoai
    {
        public int MaPhim { get; set; }
        public virtual Phim? Phim { get; set; }
        public int MaTheLoai { get; set; }
        public virtual TheLoai? TheLoai { get; set; }
    }

    public class PhongChieu
    {
        public int MaPhong { get; set; }
        [Required, MaxLength(100)]
        public string TenPhong { get; set; } = string.Empty;
        public string? LoaiPhong { get; set; }
        public int? SoLuongGhe { get; set; }
        public bool TrangThai { get; set; } = true;
        public virtual ICollection<GheNgoi> GheNgois { get; set; } = new List<GheNgoi>();
    }

    public class GheNgoi
    {
        public int MaGhe { get; set; }
        public int MaPhong { get; set; }
        public virtual PhongChieu? PhongChieu { get; set; }
        [Required, MaxLength(2)]
        public string HangGhe { get; set; } = string.Empty;
        public int SoGhe { get; set; }
        [MaxLength(30)]
        public string LoaiGhe { get; set; } = "Thuong";
        public bool TrangThai { get; set; } = true;
    }

    public class SuatChieu
    {
        public int MaSuatChieu { get; set; }
        public int MaPhim { get; set; }
        public virtual Phim? Phim { get; set; }
        public int MaPhong { get; set; }
        public virtual PhongChieu? PhongChieu { get; set; }
        public DateTime NgayChieu { get; set; }
        public TimeSpan GioBatDau { get; set; }
        public TimeSpan GioKetThuc { get; set; }
        public decimal GiaVe { get; set; }
        [MaxLength(30)]
        public string TrangThai { get; set; } = "DangMoBan";
        public virtual ICollection<GheSuatChieu> GheSuatChieus { get; set; } = new List<GheSuatChieu>();
    }

    public class GheSuatChieu
    {
        public int MaGheSuatChieu { get; set; }
        public int MaSuatChieu { get; set; }
        public virtual SuatChieu? SuatChieu { get; set; }
        public int MaGhe { get; set; }
        public virtual GheNgoi? GheNgoi { get; set; }
        public decimal GiaVe { get; set; }
        [MaxLength(30)]
        public string TrangThai { get; set; } = "Trong";
        public DateTime? ThoiGianHetHan { get; set; }
    }

    public class DatVe
    {
        public int MaDatVe { get; set; }
        public int MaNguoiDung { get; set; }
        public virtual NguoiDung? NguoiDung { get; set; }
        public int MaSuatChieu { get; set; }
        public virtual SuatChieu? SuatChieu { get; set; }
        public DateTime NgayDat { get; set; } = DateTime.Now;
        public decimal TongTien { get; set; }
        [MaxLength(30)]
        public string TrangThai { get; set; } = "ChoThanhToan";
        public virtual ICollection<ChiTietDatVe> ChiTietDatVes { get; set; } = new List<ChiTietDatVe>();
        public virtual ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();
    }

    public class ChiTietDatVe
    {
        public int MaChiTiet { get; set; }
        public int MaDatVe { get; set; }
        public virtual DatVe? DatVe { get; set; }
        public int MaGheSuatChieu { get; set; }
        public virtual GheSuatChieu? GheSuatChieu { get; set; }
        public decimal DonGia { get; set; }
        public virtual VeDienTu? VeDienTu { get; set; }
    }

    public class VeDienTu
    {
        public int MaVe { get; set; }
        public int MaChiTiet { get; set; }
        public virtual ChiTietDatVe? ChiTietDatVe { get; set; }
        [Required, MaxLength(200)]
        public string MaQR { get; set; } = string.Empty;
        public DateTime NgayPhatHanh { get; set; } = DateTime.Now;
        [MaxLength(30)]
        public string TrangThai { get; set; } = "ChuaSuDung";
        public DateTime? NgaySuDung { get; set; }
    }

    public class ThanhToan
    {
        public int MaThanhToan { get; set; }
        public int MaDatVe { get; set; }
        public virtual DatVe? DatVe { get; set; }
        [Required, MaxLength(50)]
        public string PhuongThuc { get; set; } = string.Empty;
        [MaxLength(150)]
        public string? MaGiaoDich { get; set; }
        public decimal SoTien { get; set; }
        public DateTime NgayThanhToan { get; set; } = DateTime.Now;
        [MaxLength(30)]
        public string TrangThai { get; set; } = "ChoXuLy";
    }

    public class ThongBao
    {
        public int MaThongBao { get; set; }
        public int MaNguoiDung { get; set; }
        public virtual NguoiDung? NguoiDung { get; set; }
        [Required, MaxLength(200)]
        public string TieuDe { get; set; } = string.Empty;
        public string? NoiDung { get; set; }
        public DateTime NgayGui { get; set; } = DateTime.Now;
        public bool DaDoc { get; set; } = false;
    }

    public class DanhGiaPhim
    {
        public int MaDanhGia { get; set; }
        public int MaNguoiDung { get; set; }
        public virtual NguoiDung? NguoiDung { get; set; }
        public int MaPhim { get; set; }
        public virtual Phim? Phim { get; set; }
        [Range(1, 5)]
        public int SoSao { get; set; }
        [MaxLength(1000)]
        public string? BinhLuan { get; set; }
        public DateTime NgayDanhGia { get; set; } = DateTime.Now;
    }
}
