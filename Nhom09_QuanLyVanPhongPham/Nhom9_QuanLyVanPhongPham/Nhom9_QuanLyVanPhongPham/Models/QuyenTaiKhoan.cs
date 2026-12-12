using System.ComponentModel.DataAnnotations;

namespace Nhom9_QuanLyVanPhongPham.Models
{
    public enum QuyenTaiKhoan
    {
        [Display(Name = "Khách hàng")] KhachHang,
        [Display(Name = "Nhân viên")] NhanVien,
        [Display(Name = "Admin")] Admin
    }
}
