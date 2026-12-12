using System;
using System.Collections.Generic;
using System.Linq;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class DanhMucHang
    {
        private readonly CuaHangDb db;

        public DanhMucHang(CuaHangDb db)
        {
            this.db = db;
        }

        public IQueryable<SanPham> DanhSachGoc => db.SanPham.AsNoTracking().Where(sp => sp.TrangThai
            && !db.BienTheSanPham.Any(bt => bt.MaSanPham == sp.MaSanPham));

        public List<MatHang> TuyChon(int ma)
        {
            var cacMa = db.BienTheSanPham.Where(bt => bt.MaSanPhamGoc == ma)
                .OrderBy(bt => bt.TenTuyChon).Select(bt => bt.MaSanPham).ToList();
            if (cacMa.Count == 0)
                cacMa.Add(ma);
            var gia = new BangGia(db).LayMatHang(cacMa, DateTime.Now);
            return cacMa.Where(gia.ContainsKey).Select(id => gia[id]).ToList();
        }

        public List<MatHang> TomTat(IReadOnlyList<SanPham> danhSach)
        {
            var ma = danhSach.Select(sp => sp.MaSanPham).ToArray();
            if (ma.Length == 0)
                return new List<MatHang>();

            var bienThe = db.BienTheSanPham.AsNoTracking().Where(bt => ma.Contains(bt.MaSanPhamGoc))
                .Select(bt => new { bt.MaSanPhamGoc, bt.MaSanPham }).ToList().ToLookup(bt => bt.MaSanPhamGoc);
            var bangGia = new BangGia(db).LayMatHang(ma.Concat(bienThe.SelectMany(nhom => nhom.Select(bt => bt.MaSanPham))), DateTime.Now);
            return danhSach.Select(sp =>
            {
                if (bangGia.TryGetValue(sp.MaSanPham, out var matHang))
                    return matHang;

                var tuyChon = bienThe[sp.MaSanPham].Where(bt => bangGia.ContainsKey(bt.MaSanPham))
                    .Select(bt => bangGia[bt.MaSanPham]).ToList();
                var dangBan = tuyChon.Where(bt => bt.SoLuongTon > 0).ToList();
                var giaDaiDien = dangBan.OrderBy(bt => bt.GiaBan).FirstOrDefault();
                return new MatHang
                {
                    MaSanPham = sp.MaSanPham,
                    MaLoai = sp.MaLoai,
                    TenSanPham = sp.TenSanPham,
                    ThuongHieu = sp.ThuongHieu,
                    DonViTinh = sp.DonViTinh,
                    HinhAnh = sp.HinhAnh,
                    CoTuyChon = true,
                    MaBienTheMacDinh = giaDaiDien?.MaSanPham,
                    TenTuyChonMacDinh = giaDaiDien?.TenTuyChon,
                    SoTuyChon = tuyChon.Count,
                    SoLuongTon = dangBan.Count,
                    DonGia = giaDaiDien?.DonGia ?? sp.DonGia,
                    GiaBan = giaDaiDien?.GiaBan ?? sp.DonGia,
                    ConItHang = dangBan.Count > 0 && dangBan.Sum(bt => (long)bt.SoLuongTon) <= 5
                };
            }).ToList();
        }
    }
}
