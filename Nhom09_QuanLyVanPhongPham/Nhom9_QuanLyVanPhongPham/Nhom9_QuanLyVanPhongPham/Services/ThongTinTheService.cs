using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class ThongTinTheService
    {
        private const int SoSanPhamMoi = 4;
        private const int SoNgayHienNhanMoi = 60;
        private readonly CuaHangDb db;

        public ThongTinTheService(CuaHangDb db)
        {
            this.db = db;
        }

        public IQueryable<SanPham> SanPhamMoi(DanhMucHang danhMuc)
        {
            var hienTai = DateTime.Now;
            var tuNgay = hienTai.AddDays(-SoNgayHienNhanMoi);
            return danhMuc.DanhSachGoc.Where(sp => sp.NgayTao >= tuNgay && sp.NgayTao <= hienTai)
                .OrderByDescending(sp => sp.NgayTao).ThenByDescending(sp => sp.MaSanPham).Take(SoSanPhamMoi);
        }

        public void BoSungThongTinThe(IReadOnlyList<MatHang> danhSach)
        {
            if (danhSach == null || danhSach.Count == 0)
                return;

            var maMoiNhat = new HashSet<int>(SanPhamMoi(new DanhMucHang(db)).Select(sp => sp.MaSanPham).ToList());
            var cacMa = danhSach.Select(sp => sp.MaSanPham).Distinct().ToArray();
            var danhGia = db.DanhGia.AsNoTracking()
                .Where(row => cacMa.Contains(row.MaSanPham))
                .GroupBy(row => row.MaSanPham)
                .Select(nhom => new
                {
                    Ma = nhom.Key,
                    SoLuot = nhom.Count(),
                    Diem = nhom.Average(row => (double)row.SoSao)
                })
                .ToDictionary(row => row.Ma);

            foreach (var sp in danhSach)
            {
                sp.LaSanPhamMoi = maMoiNhat.Contains(sp.MaSanPham);
                if (danhGia.TryGetValue(sp.MaSanPham, out var dg))
                {
                    sp.DiemDanhGia = dg.Diem;
                    sp.SoLuotDanhGia = dg.SoLuot;
                }
            }
        }
    }
}
