using System;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class TrangChuController : CuaHangController
    {
        [HttpGet]
        public ActionResult Index()
        {
            var danhMuc = new DanhMucHang(Db);
            var goc = danhMuc.DanhSachGoc;
            var now = DateTime.Now;
            var km = Db.SanPhamKhuyenMai.Where(x => x.KhuyenMai.TrangThai && x.KhuyenMai.NgayBatDau <= now
                && x.KhuyenMai.NgayKetThuc >= now && x.KhuyenMai.PhanTramGiam > 0);
            var idsKm = km.Select(x => x.MaSanPham);
            var hangKm = goc.Where(sp => idsKm.Contains(sp.MaSanPham) ||
                Db.BienTheSanPham.Any(bt => bt.MaSanPhamGoc == sp.MaSanPham && idsKm.Contains(bt.MaSanPham)))
                .OrderByDescending(sp => sp.MaSanPham).Take(30).ToList();
            var soLuongBanTheoGoc =
                from ct in Db.ChiTietDonHang
                where ct.DonHang.TrangThai == TrangThaiDonHang.HoanThanh
                join bt in Db.BienTheSanPham on ct.MaSanPham equals bt.MaSanPham into bienThe
                from bt in bienThe.DefaultIfEmpty()
                group ct by ((int?)bt.MaSanPhamGoc ?? ct.MaSanPham) into nhom
                select new { Ma = nhom.Key, Ban = nhom.Sum(ct => (long)ct.SoLuong) };
            var banChay = soLuongBanTheoGoc.Where(row => goc.Any(sp => sp.MaSanPham == row.Ma))
                .OrderByDescending(row => row.Ban).ThenBy(row => row.Ma).Take(15).Select(row => row.Ma).ToList();
            if (banChay.Count < 15)
            {
                var boSung = goc.Where(sp => !banChay.Contains(sp.MaSanPham))
                    .OrderBy(sp => sp.MaSanPham)
                    .Take(15 - banChay.Count)
                    .Select(sp => sp.MaSanPham)
                    .ToList();
                banChay.AddRange(boSung);
            }
            var top = goc.Where(sp => banChay.Contains(sp.MaSanPham)).ToList().OrderBy(sp => banChay.IndexOf(sp.MaSanPham)).ToList();
            var thongTinThe = new ThongTinTheService(Db);
            var model = new TrangChuMuaSam
            {
                MoiVe = new MatHang[0],
                KhuyenMai = danhMuc.TomTat(hangKm).Where(sp => sp.SoLuongTon > 0 && sp.PhanTramGiam > 0).Take(4).ToList(),
                MocKhuyenMai = km.Select(x => (DateTime?)x.KhuyenMai.NgayKetThuc).Min(),
                BanChay = danhMuc.TomTat(top)
            };
            thongTinThe.BoSungThongTinThe(
                model.KhuyenMai.Concat(model.BanChay).ToList());
            ViewBag.DaXemGanDay = DocDaXem(danhMuc);
            return View(model);
        }
    }
}
