using System;
using System.Collections.Generic;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham.ViewModels
{
    public class BoLocDonHang
    {
        public string TrangThai { get; set; }
        public string TuKhoa { get; set; }
        public int? MaDon { get; set; }
        public int? MaTaiKhoan { get; set; }
        public int? MaSanPham { get; set; }
        public int? MaLoai { get; set; }
        public string NguoiNhan { get; set; }
        public DateTime? TuNgay { get; set; }
        public DateTime? DenNgay { get; set; }
        public int? Trang { get; set; }
    }

    public class DanhSachQuanLyDonHang
    {
        public BoLocDonHang BoLoc { get; set; }
        public IDictionary<string, int> SoDonTheoTrangThai { get; set; }
        public IReadOnlyList<DonHang> DonHang { get; set; }
        public int Trang { get; set; }
        public int SoTrang { get; set; }
        public int TongSoDon { get; set; }
        public int KichThuocTrang { get; set; }
        public bool CoTrangSau { get; set; }
    }

    public class DongTongHopDon
    {
        public int Ma { get; set; }
        public string Ten { get; set; }
        public int SoDon { get; set; }
        public long TongSoLuong { get; set; }
    }

    public class TongHopDonHang
    {
        public string CachGomNhom { get; set; }
        public string TrangThai { get; set; }
        public IReadOnlyList<DongTongHopDon> Dong { get; set; }
        public int Trang { get; set; }
        public int SoTrang { get; set; }
        public int TongDong { get; set; }
        public int KichThuocTrang { get; set; }
        public bool CoTrangSau { get; set; }
    }
}
