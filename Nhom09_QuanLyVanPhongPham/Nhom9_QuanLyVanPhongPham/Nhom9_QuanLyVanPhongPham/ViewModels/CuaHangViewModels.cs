using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham.ViewModels
{
    public class AnhSanPhamNho
    {
        public AnhSanPhamNho(string hinhAnh, int? maLoai)
        {
            HinhAnh = hinhAnh;
            MaLoai = maLoai;
        }

        public string HinhAnh { get; }
        public int? MaLoai { get; }
    }

    public class MatHang
    {
        public int MaSanPham { get; set; }
        public int MaLoai { get; set; }
        public int? MaSanPhamGoc { get; set; }
        public string TenSanPham { get; set; }
        public string TenTuyChon { get; set; }
        public string ThuongHieu { get; set; }
        public string DonViTinh { get; set; }
        public int SoLuongTon { get; set; }
        public string HinhAnh { get; set; }
        public decimal DonGia { get; set; }
        public decimal GiaBan { get; set; }
        public bool CoTuyChon { get; set; }
        public int? MaBienTheMacDinh { get; set; }
        public string TenTuyChonMacDinh { get; set; }
        public int SoTuyChon { get; set; }
        public bool ConItHang { get; set; }
        public bool LaSanPhamMoi { get; set; }
        public double? DiemDanhGia { get; set; }
        public int SoLuotDanhGia { get; set; }
        public int PhanTramGiam => DonGia > 0 ? (int)Math.Round(100m * (DonGia - GiaBan) / DonGia) : 0;
    }

    public class KhuyenMaiApDung
    {
        public int MaKhuyenMai { get; set; }
        public string TenKhuyenMai { get; set; }
        public decimal PhanTramGiam { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public string PhamViTuyChon { get; set; }
    }

    public class DanhSachSanPham
    {
        public IReadOnlyList<MatHang> SanPham { get; set; }
        public string TuKhoa { get; set; }
        public int? MaLoai { get; set; }
        public string SapXep { get; set; }
        public int[] CacLoai { get; set; }
        public string[] CacThuongHieu { get; set; }
        public IReadOnlyList<ThuongHieuLoc> ThuongHieuTheoLoai { get; set; }
        public decimal? TuGia { get; set; }
        public decimal? DenGia { get; set; }
        public bool GiamGia { get; set; }
        public bool ConHang { get; set; }
        public int Trang { get; set; }
        public int SoTrang { get; set; }
        public int TongKetQua { get; set; }
    }

    public class ThuongHieuLoc
    {
        public string Ten { get; set; }
        public int SoSanPham { get; set; }
    }

    public class ChiTietSanPham
    {
        public SanPham SanPham { get; set; }
        public IReadOnlyList<MatHang> TuyChon { get; set; }
        public IReadOnlyList<HinhAnhSanPham> HinhAnh { get; set; }
        public IReadOnlyList<MatHang> LienQuan { get; set; }
        public IReadOnlyList<MatHang> CungTamGia { get; set; }
        public IReadOnlyList<MatHang> GoiY { get; set; }
        public IReadOnlyList<DanhGia> DanhGia { get; set; }
        public IDictionary<int, Nhom9_QuanLyVanPhongPham.Services.PhanHoiDanhGiaItem> PhanHoiDanhGia { get; set; }
        public IReadOnlyList<KhuyenMaiApDung> KhuyenMaiApDung { get; set; }
        public double? DiemDanhGia { get; set; }
        public int SoLuotDanhGia { get; set; }
        public bool CoTheDanhGia { get; set; }
        public int? MaTaiKhoanHienTai { get; set; }
        public bool LaQuanLyHoacNhanVien { get; set; }
    }

    public class TrangChuMuaSam
    {
        public IReadOnlyList<MatHang> MoiVe { get; set; }
        public IReadOnlyList<MatHang> BanChay { get; set; }
        public IReadOnlyList<MatHang> KhuyenMai { get; set; }
        public DateTime? MocKhuyenMai { get; set; }
    }

    public class DongGioHang
    {
        public MatHang MatHang { get; set; }
        public int MaSanPham { get; set; }
        public int SoLuong { get; set; }
        public bool CoTheMua => MatHang != null && SoLuong > 0 && SoLuong <= MatHang.SoLuongTon;
        public decimal ThanhTien => (MatHang?.GiaBan ?? 0m) * SoLuong;
    }

    public class GioHang
    {
        public IReadOnlyList<DongGioHang> Dong { get; set; }
        public long TongSoLuong => Dong.Sum(row => (long)row.SoLuong);
        public decimal TongTien => Dong.Sum(row => row.ThanhTien);
        public decimal TietKiem => Dong.Sum(row => ((row.MatHang?.DonGia ?? 0m) - (row.MatHang?.GiaBan ?? 0m)) * row.SoLuong);
        public bool CoTheDat => Dong.Count > 0 && Dong.All(row => row.CoTheMua);
    }

    public class ThongTinDatHang
    {
        [Required(ErrorMessage = "Nhập tên người nhận."), StringLength(100)]
        [Display(Name = "Tên người nhận")]
        public string TenNguoiNhan { get; set; }

        [Required(ErrorMessage = "Nhập số điện thoại người nhận."), StringLength(15)]
        [RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Nhập số điện thoại hợp lệ.")]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoaiNhan { get; set; }

        [Required(ErrorMessage = "Nhập địa chỉ giao hàng."), StringLength(255)]
        [Display(Name = "Địa chỉ giao hàng")]
        public string DiaChiNhan { get; set; }

        [StringLength(500), Display(Name = "Ghi chú")]
        public string GhiChu { get; set; }

        [DataType(DataType.Date), Display(Name = "Ngày giao mong muốn")]
        public DateTime? NgayGiaoDuKien { get; set; }

        public Guid MaXacNhan { get; set; }
        public DateTime NgayDatDuKien { get; set; }
        public GioHang Gio { get; set; }
        public decimal PhiVanChuyen { get; set; }
        [StringLength(32)] public string MaGiamGia { get; set; }
        public decimal TienGiamTheoMa { get; set; }
        public decimal TongThanhToan => (Gio?.TongTien ?? 0m) - TienGiamTheoMa + PhiVanChuyen;
    }

    public class VoucherKhaDung
    {
        public string Ma { get; set; }
        public decimal? PhanTram { get; set; }
        public decimal? SoTien { get; set; }
        public decimal DonToiThieu { get; set; }
        public DateTime HetHan { get; set; }
        public int LuotConLai { get; set; }
        public decimal SoTienGiamDuKien { get; set; }
        public bool DuDieuKien { get; set; }
        public decimal ThieuBaoNhieu { get; set; }
        public bool DangApDung { get; set; }
    }

    public class DonCuaToi
    {
        public IReadOnlyList<DonHang> DonHang { get; set; }
        public string TrangThai { get; set; }
        public int Trang { get; set; }
        public bool CoTrangSau { get; set; }
    }

    public class DatLaiMatKhauNhap
    {
        public string Ma { get; set; }

        [Required, StringLength(128, MinimumLength = 8), Display(Name = "Mật khẩu mới")]
        public string MatKhauMoi { get; set; }

        [Required, StringLength(128), Compare(nameof(MatKhauMoi), ErrorMessage = "Mật khẩu nhập lại chưa khớp.")]
        [Display(Name = "Nhập lại mật khẩu mới")]
        public string NhapLai { get; set; }
    }

    public class DangNhap
    {
        public bool GhiNho { get; set; }

        [Required(ErrorMessage = "Nhập tên đăng nhập."), StringLength(50)]
        [Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; }

        [Required(ErrorMessage = "Nhập mật khẩu."), StringLength(128), DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        public string ReturnUrl { get; set; }
    }

    public class HoSoKhach
    {
        [Required(ErrorMessage = "Nhập họ tên."), StringLength(100), Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [StringLength(15), RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Nhập số điện thoại hợp lệ.")]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; }

        [StringLength(255), Display(Name = "Địa chỉ")]
        public string DiaChi { get; set; }
    }

    public class DoiMatKhau
    {
        [Required, StringLength(128), Display(Name = "Mật khẩu hiện tại")]
        public string MatKhauCu { get; set; }

        [Required, StringLength(128, MinimumLength = 8, ErrorMessage = "Mật khẩu mới cần từ 8 đến 128 ký tự.")]
        [Display(Name = "Mật khẩu mới")]
        public string MatKhauMoi { get; set; }

        [Required, StringLength(128), Compare(nameof(MatKhauMoi), ErrorMessage = "Mật khẩu nhập lại chưa khớp.")]
        [Display(Name = "Nhập lại mật khẩu mới")]
        public string NhapLai { get; set; }
    }

    public class DangKy : DangNhap
    {
        [Required(ErrorMessage = "Nhập lại mật khẩu."), StringLength(128)]
        [Compare(nameof(MatKhau), ErrorMessage = "Mật khẩu nhập lại chưa khớp.")]
        [Display(Name = "Nhập lại mật khẩu")]
        public string NhapLaiMatKhau { get; set; }

        [Required(ErrorMessage = "Nhập họ tên."), StringLength(100)]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Nhập email."), EmailAddress, StringLength(150)]
        public string Email { get; set; }

        [Required(ErrorMessage = "Nhập số điện thoại."), StringLength(15)]
        [RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Nhập số điện thoại hợp lệ.")]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; }

        [StringLength(255), Display(Name = "Địa chỉ")]
        public string DiaChi { get; set; }
    }
}
