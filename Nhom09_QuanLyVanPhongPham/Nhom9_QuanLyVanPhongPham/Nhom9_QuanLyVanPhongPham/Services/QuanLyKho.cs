using System;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public static class QuanLyKho
    {
        public const int NguongSapHet = 5;

        public static void Ghi(CuaHangDb db, SanPham sp, int thayDoi, string loai, int taiKhoan,
            DateTime thoiDiem, DonHang don = null, string ghiChu = null)
        {
            if (thayDoi == 0) return;
            // Đơn mới được lưu trước khi ghi kho để lấy mã đơn trong cùng giao dịch.
            db.LichSuKho.Add(new LichSuKho
            {
                MaSanPham = sp.MaSanPham, MaTaiKhoan = taiKhoan, MaDonHang = don?.MaDonHang,
                Loai = loai, SoLuongThayDoi = thayDoi, TonSau = sp.SoLuongTon,
                GhiChu = ghiChu, ThoiDiem = thoiDiem
            });
        }
    }
}
