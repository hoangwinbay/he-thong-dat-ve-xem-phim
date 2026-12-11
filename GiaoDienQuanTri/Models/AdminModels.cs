using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiaoDienQuanTri.Models
{
    [Table("NguoiDung")]
    public class NguoiDung
    {
        [Key]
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

    [Table("Phim")]
    public class Phim
    {
        [Key]
        public int MaPhim { get; set; }
        [Required, MaxLength(200)]
        public string TenPhim { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        [MaxLength(150)]
        public string? DaoDien { get; set; }
        public string? DienVien { get; set; }
        public int ThoiLuong { get; set; }
        [Column(TypeName = "date")]
        public DateTime? NgayKhoiChieu { get; set; }
        [Column(TypeName = "date")]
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
    }

    [Table("TheLoai")]
    public class TheLoai
    {
        [Key]
        public int MaTheLoai { get; set; }
        [Required, MaxLength(100)]
        public string TenTheLoai { get; set; } = string.Empty;
        public virtual ICollection<PhimTheLoai> PhimTheLoais { get; set; } = new List<PhimTheLoai>();
    }

    [Table("Phim_TheLoai")]
    public class PhimTheLoai
    {
        public int MaPhim { get; set; }
        public virtual Phim? Phim { get; set; }
        public int MaTheLoai { get; set; }
        public virtual TheLoai? TheLoai { get; set; }
    }

    // ======================== QUẢN LÝ ĐẶT VÉ & VÉ ĐIỆN TỬ (SOA DTOs) ========================
    public class DonDatVeAdmin
    {
        public int MaDatVe { get; set; }
        public int MaNguoiDung { get; set; }
        public string TenNguoiDung { get; set; } = string.Empty;
        public string EmailNguoiDung { get; set; } = string.Empty;
        public string? SoDienThoai { get; set; }

        public int MaSuatChieu { get; set; }
        public int MaPhim { get; set; }
        public string TenPhim { get; set; } = string.Empty;
        public string? PosterPhim { get; set; }
        public string TenPhong { get; set; } = string.Empty;
        public DateTime NgayChieu { get; set; }
        public TimeSpan GioBatDau { get; set; }
        public TimeSpan GioKetThuc { get; set; }

        public DateTime NgayDat { get; set; }
        public decimal TongTien { get; set; }
        public string TrangThai { get; set; } = "ChoThanhToan";
        public List<ChiTietGheAdmin> DanhSachGhe { get; set; } = new();
    }

    public class ChiTietGheAdmin
    {
        public int MaChiTiet { get; set; }
        public int MaGheSuatChieu { get; set; }
        public int MaGhe { get; set; }
        public string HangGhe { get; set; } = string.Empty;
        public int SoGhe { get; set; }
        public string ViTriGhe => $"{HangGhe}{SoGhe}";
        public string LoaiGhe { get; set; } = string.Empty;
        public decimal DonGia { get; set; }
    }

    public class ThanhToanAdmin
    {
        public int MaThanhToan { get; set; }
        public int MaDatVe { get; set; }
        public string PhuongThuc { get; set; } = string.Empty;
        public string? MaGiaoDich { get; set; }
        public decimal SoTien { get; set; }
        public DateTime NgayThanhToan { get; set; }
        public string TrangThai { get; set; } = string.Empty;
    }

    public class VeDienTuAdmin
    {
        public int MaVe { get; set; }
        public int MaChiTiet { get; set; }
        public int MaDatVe { get; set; }
        public string MaQR { get; set; } = string.Empty;
        public DateTime NgayPhatHanh { get; set; }
        public string TrangThai { get; set; } = "ChuaSuDung";
        public DateTime? NgaySuDung { get; set; }
        public string TenKhachHang { get; set; } = string.Empty;
        public string EmailKhachHang { get; set; } = string.Empty;
        public string? SoDienThoai { get; set; }
        public string TenPhim { get; set; } = string.Empty;
        public string TenPhong { get; set; } = string.Empty;
        public DateTime NgayChieu { get; set; }
        public TimeSpan GioBatDau { get; set; }
        public string HangGhe { get; set; } = string.Empty;
        public int SoGhe { get; set; }
        public string ViTriGhe => $"{HangGhe}{SoGhe}";
        public string LoaiGhe { get; set; } = string.Empty;
        public decimal GiaVe { get; set; }
    }

    public class KetQuaSoatVeAdmin
    {
        public bool HopLe { get; set; }
        public string ThongBao { get; set; } = string.Empty;
        public int MaVe { get; set; }
        public string MaQR { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;
        public DateTime? NgaySuDung { get; set; }
        public int MaDatVe { get; set; }
        public string TenKhachHang { get; set; } = string.Empty;
        public string? SoDienThoai { get; set; }
        public string TenPhim { get; set; } = string.Empty;
        public string? PosterPhim { get; set; }
        public string TenPhong { get; set; } = string.Empty;
        public DateTime NgayChieu { get; set; }
        public TimeSpan GioBatDau { get; set; }
        public string ViTriGhe { get; set; } = string.Empty;
        public string LoaiGhe { get; set; } = string.Empty;
        public decimal GiaVe { get; set; }
    }
}
