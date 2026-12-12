using System;
using System.ComponentModel.DataAnnotations;

namespace Nhom9_QuanLyVanPhongPham.ViewModels
{
    public class HoSoQuanTriNhap
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên."), StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [StringLength(15, ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
        [RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Nhập số điện thoại hợp lệ (7–15 chữ số).")]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; }
    }

    public class HoSoQuanTriTrang
    {
        public string TenDangNhap { get; set; }
        public string Email { get; set; }
        public string TenVaiTro { get; set; }
        public bool LaAdmin { get; set; }
        public DateTime NgayTao { get; set; }
        public HoSoQuanTriNhap ThongTin { get; set; }
        public DoiMatKhau MatKhau { get; set; }
    }
}
