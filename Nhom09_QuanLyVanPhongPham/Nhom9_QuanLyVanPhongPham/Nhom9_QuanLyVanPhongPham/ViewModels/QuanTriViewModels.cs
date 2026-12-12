using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham.ViewModels
{
    public class PhanTrangQuanTri
    {
        public int TrangHienTai { get; set; }
        public int TongTrang { get; set; }
        public int TongMuc { get; set; }
        public int KichThuocTrang { get; set; }
        public string DonVi { get; set; }
        public Func<int, string> TaoLienKet { get; set; }
    }

    public class LoaiSanPhamNhap
    {
        [Required(ErrorMessage = "Nhập thứ tự hiển thị."), Range(0, int.MaxValue, ErrorMessage = "Thứ tự hiển thị phải từ 0 trở lên.")]
        [Display(Name = "Thứ tự hiển thị")]
        public int? ThuTu { get; set; }

        [Display(Name = "Danh mục cha")] public int? MaLoaiCha { get; set; }

        [Required, StringLength(100), Display(Name = "Tên danh mục")]
        public string TenLoai { get; set; }

        [StringLength(500), Display(Name = "Mô tả")]
        public string MoTa { get; set; }
    }

    public class SanPhamNhap
    {
        [Required(ErrorMessage = "Vui lòng nhập thương hiệu sản phẩm."), StringLength(100), Display(Name = "Thương hiệu")]
        public string ThuongHieu { get; set; }

        [Required(ErrorMessage = "Nhập đơn vị tính."), StringLength(30), Display(Name = "Đơn vị tính")]
        public string DonViTinh { get; set; }

        [Required, StringLength(200), Display(Name = "Tên sản phẩm")]
        public string TenSanPham { get; set; }

        [Required, Display(Name = "Đơn giá")]
        public decimal? DonGia { get; set; }

        [Required, Range(0, int.MaxValue), Display(Name = "Số lượng tồn")]
        public int? SoLuongTon { get; set; }
        public int? TonKhiMo { get; set; }

        [StringLength(255), Display(Name = "Đường dẫn ảnh đại diện")]
        public string HinhAnh { get; set; }

        [StringLength(5000), Display(Name = "Mô tả")]
        public string MoTa { get; set; }

        [Display(Name = "Danh mục"), Range(1, int.MaxValue)]
        public int MaLoai { get; set; }

        [Display(Name = "Đang bán")]
        public bool TrangThai { get; set; }

        public int? MaGoc { get; set; }

        [StringLength(100), Display(Name = "Tên tùy chọn")]
        public string TenTuyChon { get; set; }

        [StringLength(3000), Display(Name = "Ảnh bổ sung, mỗi đường dẫn một dòng")]
        public string AnhBoSung { get; set; }

        public List<TuyChonSanPhamNhap> TuyChon { get; set; } = new List<TuyChonSanPhamNhap>();

        [Display(Name = "Chuyển tồn hiện tại sang tùy chọn đầu tiên")]
        public bool ChuyenTon { get; set; }
    }

    public class TuyChonSanPhamNhap
    {
        public int? MaSanPham { get; set; }
        public string TenTuyChon { get; set; }
        public decimal? DonGia { get; set; }
        public int? SoLuongTon { get; set; }
        public int? TonKhiMo { get; set; }
        public bool TrangThai { get; set; }
        public bool Xoa { get; set; }
    }

    public class SanPhamQuanTri
    {
        public SanPham SanPham { get; set; }
        public int? MaGoc { get; set; }
        public string TenSanPhamGoc { get; set; }
        public string TenTuyChon { get; set; }
        public bool CoBienThe { get; set; }
        public int SoBienThe { get; set; }
        public long TongTonBienThe { get; set; }
    }

    public class DanhSachSanPhamQuanTri
    {
        public IReadOnlyList<SanPhamQuanTri> SanPham { get; set; }
        public string TuKhoa { get; set; }
        public int? MaLoai { get; set; }
        public string TrangThai { get; set; }
        public string SapXep { get; set; }
        public int Trang { get; set; }
        public int TongTrang { get; set; }
        public int TongSo { get; set; }
        public int KichThuocTrang { get; set; }
    }

    public class DanhSachKhoHangQuanTri
    {
        public IReadOnlyList<SanPham> SanPham { get; set; }
        public string TuKhoa { get; set; }
        public int? MaLoai { get; set; }
        public string MucTon { get; set; }
        public int TongTatCa { get; set; }
        public int SoSapHet { get; set; }
        public int SoHetHang { get; set; }
        public int Trang { get; set; }
        public int TongTrang { get; set; }
        public int TongKetQua { get; set; }
        public int KichThuocTrang { get; set; }
    }

    public class KhuyenMaiNhap
    {
        [Required, StringLength(200), Display(Name = "Tên khuyến mãi")]
        public string TenKhuyenMai { get; set; }

        [StringLength(500), Display(Name = "Mô tả")]
        public string MoTa { get; set; }

        [Required, Display(Name = "Phần trăm giảm")]
        public decimal? PhanTramGiam { get; set; }

        [Required, Display(Name = "Bắt đầu")]
        public DateTime? NgayBatDau { get; set; }

        [Required, Display(Name = "Kết thúc")]
        public DateTime? NgayKetThuc { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool TrangThai { get; set; }

        public int[] MaSanPhamChon { get; set; }
    }

    public class TaiKhoanQuanTri
    {
        public int MaTaiKhoan { get; set; }
        public string TenDangNhap { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public int SoDon { get; set; }
        public decimal TongDaMua { get; set; }

        [Display(Name = "Vai trò")]
        public QuyenTaiKhoan Quyen { get; set; }

        [Display(Name = "Cho phép đăng nhập")]
        public bool TrangThai { get; set; }
    }

    public class TaiKhoanQuanTriNhap
    {
        [Required(ErrorMessage = "Nhập tên đăng nhập."), StringLength(50), Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; }

        [Required(ErrorMessage = "Nhập họ tên."), StringLength(100), Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Nhập email."), EmailAddress, StringLength(150)]
        public string Email { get; set; }

        [Required(ErrorMessage = "Nhập số điện thoại."), StringLength(15), Display(Name = "Số điện thoại")]
        [RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Nhập số điện thoại hợp lệ.")]
        public string SoDienThoai { get; set; }

        [Required, Display(Name = "Vai trò")]
        public QuyenTaiKhoan? Quyen { get; set; }

        [Required(ErrorMessage = "Nhập mật khẩu tạm."), Display(Name = "Mật khẩu tạm")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Mật khẩu cần từ 8 đến 128 ký tự.")]
        public string MatKhauTam { get; set; }
    }

    public class DanhSachTaiKhoanQuanTri
    {
        public IReadOnlyList<TaiKhoanQuanTri> TaiKhoan { get; set; }
        public string TuKhoa { get; set; }
        public string Quyen { get; set; }
        public string TrangThai { get; set; }
        public int MaHienTai { get; set; }
        public int TongTatCa { get; set; }
        public int SoAdmin { get; set; }
        public int SoNhanVien { get; set; }
        public int SoKhachHang { get; set; }
    }

    public class DongDoanhThu
    {
        public DateTime Ky { get; set; }
        public int SoDon { get; set; }
        public decimal TongTien { get; set; }
    }

    public class BaoCaoDoanhThu
    {
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public string Theo { get; set; }
        public IReadOnlyList<DongDoanhThu> Dong { get; set; }
        public IReadOnlyList<DoanhThuTheoLoai> TheoLoai { get; set; }
        public IReadOnlyList<BanChay> TopSanPham { get; set; }
        public IReadOnlyList<SanPham> HangSapHet { get; set; }
        public decimal? KyTruoc { get; set; }
    }

    public class TongQuanQuanTri
    {
        public decimal DoanhThuHomNay { get; set; }
        public int SoDonHomNay { get; set; }
        public decimal DoanhThuThang { get; set; }
        public int SoDonThang { get; set; }
        public string KyHomNay { get; set; }
        public string KyThang { get; set; }
        public int ChoXuLy { get; set; }
        public int DaXacNhan { get; set; }
        public int SapHet { get; set; }
        public int HetHang { get; set; }
        public IReadOnlyList<SanPham> HangSapHet { get; set; }
        public IReadOnlyList<BanChay> BanChay { get; set; }
        public IReadOnlyList<DonHang> DonCanXuLy { get; set; }
        public IReadOnlyList<DongDoanhThu> DoanhThu7Ngay { get; set; }
    }

    public class BanChay
    {
        public int MaSanPham { get; set; }
        public decimal TienHang { get; set; }
        public string Ten { get; set; }
        public long SoLuong { get; set; }
    }

    public class MucDanhMucQuanTri
    {
        public LoaiSanPham Loai { get; set; }
        public int SoSanPham { get; set; }
    }

    public class NhomDanhMucQuanTri
    {
        public LoaiSanPham Loai { get; set; }
        public int SoSanPham { get; set; }
        public IReadOnlyList<MucDanhMucQuanTri> DanhMucCon { get; set; }
    }

    public class DoanhThuTheoLoai
    {
        public string TenLoai { get; set; }
        public decimal TienHang { get; set; }
    }

    public class MaGiamGiaNhap
    {
        [Required, StringLength(32), RegularExpression(@"^[a-zA-Z0-9_-]+$")] public string Ma { get; set; }
        public decimal? PhanTram { get; set; }
        public decimal? SoTien { get; set; }
        [Required] public decimal? DonToiThieu { get; set; }
        [Required] public DateTime? HetHan { get; set; }
        [Required, Range(1, int.MaxValue)] public int? LuotToiDa { get; set; }
        public bool TrangThai { get; set; }
    }
}
