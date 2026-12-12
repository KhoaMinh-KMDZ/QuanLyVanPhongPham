using System;
using System.Collections.Generic;
using System.Linq;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class BangGia
    {
        private readonly CuaHangDb db;

        public BangGia(CuaHangDb db)
        {
            this.db = db;
        }

        public Dictionary<int, MatHang> LayMatHang(IEnumerable<int> maSanPham, DateTime thoiDiem)
        {
            var ma = maSanPham.Distinct().ToArray();
            if (ma.Length == 0)
                return new Dictionary<int, MatHang>();

            var sanPham = db.SanPham.AsNoTracking()
                .Where(sp => ma.Contains(sp.MaSanPham) && sp.TrangThai
                    && !db.BienTheSanPham.Any(bt => bt.MaSanPhamGoc == sp.MaSanPham))
                .ToList();
            var bienThe = db.BienTheSanPham.AsNoTracking().Where(bt => ma.Contains(bt.MaSanPham))
                .Select(bt => new
                {
                    bt.MaSanPham, bt.MaSanPhamGoc, bt.TenTuyChon,
                    bt.SanPhamGoc.TenSanPham, bt.SanPhamGoc.HinhAnh,
                    bt.SanPhamGoc.ThuongHieu, bt.SanPhamGoc.DonViTinh,
                    GocDangBan = bt.SanPhamGoc.TrangThai
                })
                .ToDictionary(bt => bt.MaSanPham);

            var maApDung = ma.Concat(bienThe.Values.Select(bt => bt.MaSanPhamGoc)).Distinct().ToArray();
            var mucGiam = db.SanPhamKhuyenMai
                .Where(km => maApDung.Contains(km.MaSanPham) && km.KhuyenMai.TrangThai
                    && km.KhuyenMai.NgayBatDau <= thoiDiem && km.KhuyenMai.NgayKetThuc >= thoiDiem)
                .GroupBy(km => km.MaSanPham)
                .Select(nhom => new { Ma = nhom.Key, PhanTram = nhom.Max(km => km.KhuyenMai.PhanTramGiam) })
                .ToDictionary(row => row.Ma, row => row.PhanTram);

            var ketQua = new Dictionary<int, MatHang>();
            foreach (var sp in sanPham)
            {
                bienThe.TryGetValue(sp.MaSanPham, out var bt);
                if (bt != null && !bt.GocDangBan)
                    continue;

                mucGiam.TryGetValue(sp.MaSanPham, out var phanTram);
                if (bt != null && mucGiam.TryGetValue(bt.MaSanPhamGoc, out var phanTramGoc))
                    phanTram = Math.Max(phanTram, phanTramGoc);

                ketQua.Add(sp.MaSanPham, new MatHang
                {
                    MaSanPham = sp.MaSanPham,
                    MaLoai = sp.MaLoai,
                    MaSanPhamGoc = bt?.MaSanPhamGoc,
                    TenSanPham = bt?.TenSanPham ?? sp.TenSanPham,
                    TenTuyChon = bt?.TenTuyChon,
                    ThuongHieu = bt == null ? sp.ThuongHieu : bt.ThuongHieu,
                    DonViTinh = bt?.DonViTinh ?? sp.DonViTinh,
                    SoLuongTon = sp.SoLuongTon,
                    ConItHang = sp.SoLuongTon > 0 && sp.SoLuongTon <= 5,
                    HinhAnh = string.IsNullOrWhiteSpace(sp.HinhAnh) ? bt?.HinhAnh : sp.HinhAnh,
                    DonGia = sp.DonGia,
                    GiaBan = Math.Round(sp.DonGia * (1m - phanTram / 100m), 2, MidpointRounding.AwayFromZero)
                });
            }

            return ketQua;
        }

        public GioHang DocGio(IReadOnlyDictionary<int, int> gio, DateTime thoiDiem)
        {
            var bangGia = LayMatHang(gio.Keys, thoiDiem);
            return new GioHang
            {
                Dong = gio.Select(row =>
                {
                    bangGia.TryGetValue(row.Key, out var matHang);
                    return new DongGioHang { MaSanPham = row.Key, SoLuong = row.Value, MatHang = matHang };
                }).ToList()
            };
        }
    }
}
