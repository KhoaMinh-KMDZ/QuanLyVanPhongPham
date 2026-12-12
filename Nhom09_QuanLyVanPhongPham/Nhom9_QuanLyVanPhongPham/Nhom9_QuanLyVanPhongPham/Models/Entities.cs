using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Nhom9_QuanLyVanPhongPham.Models
{
    [Table("LoaiSanPham")]
    public class LoaiSanPham
    {
        [Key] public int MaLoai { get; set; }
        public int? MaLoaiCha { get; set; }
        public int ThuTu { get; set; }
        [Required, StringLength(100)] public string TenLoai { get; set; }
        [StringLength(500)] public string MoTa { get; set; }
    }

    [Table("SanPham")]
    public class SanPham
    {
        [Key] public int MaSanPham { get; set; }
        [Required, StringLength(200)] public string TenSanPham { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed), StringLength(301)] public string TenTimKiem { get; set; }
        [StringLength(100)] public string ThuongHieu { get; set; }
        [Required, StringLength(30)] public string DonViTinh { get; set; } = "Cái";
        [DatabaseGenerated(DatabaseGeneratedOption.Computed), Column(TypeName = "datetime2")] public DateTime NgayTao { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuongTon { get; set; }
        [StringLength(255)] public string HinhAnh { get; set; }
        public string MoTa { get; set; }
        public int MaLoai { get; set; }
        public bool TrangThai { get; set; }
        [ForeignKey("MaLoai")] public LoaiSanPham Loai { get; set; }
    }

    [Table("HinhAnhSanPham")]
    public class HinhAnhSanPham
    {
        [Key] public int MaHinhAnh { get; set; }
        public int MaSanPham { get; set; }
        [Required, StringLength(255)] public string DuongDan { get; set; }
        [StringLength(200)] public string ChuThich { get; set; }
        public int ThuTu { get; set; }
    }

    [Table("BienTheSanPham")]
    public class BienTheSanPham
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.None)] public int MaSanPham { get; set; }
        public int MaSanPhamGoc { get; set; }
        [Required, StringLength(100)] public string TenTuyChon { get; set; }
        [ForeignKey("MaSanPhamGoc")] public SanPham SanPhamGoc { get; set; }
    }

    [Table("TaiKhoan")]
    public class TaiKhoan
    {
        [Key] public int MaTaiKhoan { get; set; }
        [Required, StringLength(50)] public string TenDangNhap { get; set; }
        [Required, StringLength(255)] public string MatKhauMaHoa { get; set; }
        [Required, StringLength(100)] public string HoTen { get; set; }
        [Required, StringLength(150)] public string Email { get; set; }
        [StringLength(15), Column(TypeName = "varchar")] public string SoDienThoai { get; set; }
        [StringLength(255)] public string DiaChi { get; set; }
        public bool VaiTro { get; set; }
        public bool LaNhanVien { get; set; }
        public bool CanDoiMatKhau { get; set; }
        public bool TrangThai { get; set; }
        [Column(TypeName = "datetime2")] public DateTime NgayTao { get; set; }
        [NotMapped] public QuyenTaiKhoan Quyen => VaiTro ? QuyenTaiKhoan.Admin
            : LaNhanVien ? QuyenTaiKhoan.NhanVien : QuyenTaiKhoan.KhachHang;
    }

    [Table("DatLaiMatKhau")]
    public class DatLaiMatKhau
    {
        [Key, StringLength(64)] public string MaToken { get; set; }
        public int MaTaiKhoan { get; set; }
        [Column(TypeName = "datetime2")] public DateTime HetHan { get; set; }
        public bool DaDung { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed), Column(TypeName = "datetime2")] public DateTime NgayTao { get; set; }
    }

    [Table("YeuThich")]
    public class YeuThich
    {
        [Key, Column(Order = 0)] public int MaTaiKhoan { get; set; }
        [Key, Column(Order = 1)] public int MaSanPham { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed), Column(TypeName = "datetime2")] public DateTime NgayThem { get; set; }
    }

    [Table("KhuyenMai")]
    public class KhuyenMai
    {
        [Key] public int MaKhuyenMai { get; set; }
        [Required, StringLength(200)] public string TenKhuyenMai { get; set; }
        [StringLength(500)] public string MoTa { get; set; }
        public decimal PhanTramGiam { get; set; }
        [Column(TypeName = "datetime2")] public DateTime NgayBatDau { get; set; }
        [Column(TypeName = "datetime2")] public DateTime NgayKetThuc { get; set; }
        public bool TrangThai { get; set; }
    }

    [Table("SanPhamKhuyenMai")]
    public class SanPhamKhuyenMai
    {
        [Key, Column(Order = 0)] public int MaSanPham { get; set; }
        [Key, Column(Order = 1)] public int MaKhuyenMai { get; set; }
        [ForeignKey("MaKhuyenMai")] public KhuyenMai KhuyenMai { get; set; }
    }

    [Table("DonHang")]
    public class DonHang
    {
        [Key] public int MaDonHang { get; set; }
        public int MaTaiKhoan { get; set; }
        [Column(TypeName = "datetime2")] public DateTime NgayDat { get; set; }
        [Column(TypeName = "datetime2")] public DateTime? NgayGiaoDuKien { get; set; }
        [Column(TypeName = "datetime2")] public DateTime? NgayHoanThanh { get; set; }
        public bool DaTruTon { get; set; }
        [Required, StringLength(100)] public string TenNguoiNhan { get; set; }
        [Required, StringLength(15), Column(TypeName = "varchar")] public string SoDienThoaiNhan { get; set; }
        [Required, StringLength(255)] public string DiaChiNhan { get; set; }
        [StringLength(500)] public string GhiChu { get; set; }
        [Required, StringLength(20)] public string TrangThai { get; set; }
        public decimal TongTien { get; set; }
        public decimal PhiVanChuyen { get; set; }
        public decimal TienGiamTheoMa { get; set; }
        [StringLength(32)] public string MaGiamGiaLucDat { get; set; }
        [StringLength(500)] public string GhiChuNoiBo { get; set; }
        public ICollection<ChiTietDonHang> ChiTiet { get; set; } = new List<ChiTietDonHang>();
        public ICollection<LichSuTrangThaiDonHang> LichSu { get; set; } = new List<LichSuTrangThaiDonHang>();
    }

    [Table("ChiTietDonHang")]
    public class ChiTietDonHang
    {
        [Key, Column(Order = 0)] public int MaDonHang { get; set; }
        [Key, Column(Order = 1)] public int MaSanPham { get; set; }
        [StringLength(200)] public string TenSanPhamLucDat { get; set; }
        [StringLength(100)] public string TenTuyChonLucDat { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        [ForeignKey("MaDonHang")] public DonHang DonHang { get; set; }
        [ForeignKey("MaSanPham")] public SanPham SanPham { get; set; }
    }

    [Table("LichSuTrangThaiDonHang")]
    public class LichSuTrangThaiDonHang
    {
        [Key] public int MaLichSu { get; set; }
        public int MaDonHang { get; set; }
        public int MaTaiKhoan { get; set; }
        [Required, StringLength(20)] public string TrangThai { get; set; }
        [Column(TypeName = "datetime2")] public DateTime ThoiDiem { get; set; }
        [StringLength(500)] public string LyDo { get; set; }
        [ForeignKey("MaDonHang")] public DonHang DonHang { get; set; }
        [ForeignKey("MaTaiKhoan")] public TaiKhoan NguoiThucHien { get; set; }
    }
}

namespace Nhom9_QuanLyVanPhongPham.Models
{
    [Table("DanhGia")]
    public class DanhGia
    {
        [Key, Column(Order = 0)] public int MaSanPham { get; set; }
        [Key, Column(Order = 1)] public int MaTaiKhoan { get; set; }
        [Range(1, 5)] public int SoSao { get; set; }
        [Required, StringLength(500)] public string BinhLuan { get; set; }
        [Column(TypeName = "datetime2")] public DateTime NgayTao { get; set; }
        [ForeignKey("MaTaiKhoan")] public TaiKhoan TacGia { get; set; }
    }
}

namespace Nhom9_QuanLyVanPhongPham.Models
{
    [Table("LichSuKho")]
    public class LichSuKho
    {
        [Key] public int MaLichSu { get; set; }
        public int MaSanPham { get; set; }
        public int MaTaiKhoan { get; set; }
        public int? MaDonHang { get; set; }
        [Required, StringLength(16)] public string Loai { get; set; }
        public int SoLuongThayDoi { get; set; }
        public int TonSau { get; set; }
        [StringLength(255)] public string GhiChu { get; set; }
        [Column(TypeName = "datetime2")] public DateTime ThoiDiem { get; set; }
        [ForeignKey("MaSanPham")] public SanPham SanPham { get; set; }
    }

    [Table("MaGiamGia")]
    public class MaGiamGia
    {
        [Key, StringLength(32)] public string Ma { get; set; }
        public decimal? PhanTram { get; set; }
        public decimal? SoTien { get; set; }
        public decimal DonToiThieu { get; set; }
        [Column(TypeName = "datetime2")] public DateTime HetHan { get; set; }
        public int LuotToiDa { get; set; }
        public int LuotDaDung { get; set; }
        public bool TrangThai { get; set; }
    }

    [Table("MaGiamGiaSuDung")]
    public class MaGiamGiaSuDung
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.None)] public int MaDonHang { get; set; }
        [Required, StringLength(32)] public string Ma { get; set; }
        public int MaTaiKhoan { get; set; }
        [Column(TypeName = "datetime2")] public DateTime NgayDung { get; set; }
    }
}
