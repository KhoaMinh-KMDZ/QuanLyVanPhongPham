using System;
using System.Linq;
using System.Globalization;
using Nhom9_QuanLyVanPhongPham.Services;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class DoanhThuController : AdminController
    {
        [HttpGet]
        public ActionResult Index(DateTime? tuNgay, DateTime? denNgay, string theo, bool xuatCsv = false)
        {
            var cuoi = denNgay?.Date ?? DateTime.Today;
            var dau = tuNgay?.Date ?? DateTime.Today.AddDays(-29);
            var theoThang = theo == "thang";
            var model = new BaoCaoDoanhThu
            {
                TuNgay = dau, DenNgay = cuoi, Theo = theoThang ? "thang" : "ngay",
                Dong = new DongDoanhThu[0], TheoLoai = new DoanhThuTheoLoai[0],
                TopSanPham = new BanChay[0], HangSapHet = new SanPham[0]
            };

            if (cuoi < dau)
                ModelState.AddModelError("", "Ngày kết thúc phải từ ngày bắt đầu trở đi.");
            if (!ModelState.IsValid)
                return View(model);

            var don = Db.DonHang.AsNoTracking()
                .Where(row => row.TrangThai == TrangThaiDonHang.HoanThanh && row.NgayHoanThanh >= dau);
            if (cuoi < DateTime.MaxValue.Date)
            {
                var mocKetThuc = cuoi.AddDays(1);
                don = don.Where(row => row.NgayHoanThanh < mocKetThuc);
            }

            var thongKe = don.GroupBy(row => new
            {
                row.NgayHoanThanh.Value.Year,
                row.NgayHoanThanh.Value.Month,
                Day = theoThang ? 1 : row.NgayHoanThanh.Value.Day
            }).Select(nhom => new
            {
                Ky = nhom.Key,
                SoDon = nhom.Count(),
                TongTien = nhom.Sum(row => row.TongTien)
            }).OrderBy(row => row.Ky.Year).ThenBy(row => row.Ky.Month).ThenBy(row => row.Ky.Day).ToList();

            model.Dong = thongKe.Select(row => new DongDoanhThu
            {
                Ky = new DateTime(row.Ky.Year, row.Ky.Month, row.Ky.Day),
                SoDon = row.SoDon, TongTien = row.TongTien
            }).ToList();
            if (xuatCsv)
            {
                var tongDon = model.Dong.Sum(row => (long)row.SoDon);
                var tongTien = model.Dong.Sum(row => row.TongTien);
                var dongXuat = model.Dong.Select((row, index) => new object[]
                {
                    index + 1,
                    row.Ky.ToString(theoThang ? "MM/yyyy" : "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    row.SoDon,
                    Math.Round(row.TongTien, 0),
                    row.SoDon > 0 ? Math.Round(row.TongTien / row.SoDon, 0) : 0m
                }).ToList();

                dongXuat.Add(new object[]
                {
                    "",
                    "Tổng cộng",
                    tongDon,
                    Math.Round(tongTien, 0),
                    tongDon > 0 ? Math.Round(tongTien / tongDon, 0) : 0m
                });

                return TepCsv.Tao(
                    "doanh-thu-" + dau.ToString("yyyyMMdd") + "-" + cuoi.ToString("yyyyMMdd") + ".csv",
                    new[] { "STT", "Kỳ báo cáo", "Đơn hoàn thành", "Tổng thanh toán (VNĐ)", "Trung bình / đơn (VNĐ)" },
                    dongXuat);
            }

            var doDaiKy = (cuoi - dau).Days + 1;
            if ((dau - DateTime.MinValue).Days >= doDaiKy)
            {
                var dauKyTruoc = dau.AddDays(-doDaiKy);
                model.KyTruoc = Db.DonHang.AsNoTracking().Where(row => row.TrangThai == TrangThaiDonHang.HoanThanh
                    && row.NgayHoanThanh >= dauKyTruoc && row.NgayHoanThanh < dau).Sum(row => (decimal?)row.TongTien) ?? 0;
            }
            model.TheoLoai = Db.ChiTietDonHang.Where(ct => don.Any(dh => dh.MaDonHang == ct.MaDonHang))
                .GroupBy(ct => ct.SanPham.Loai.TenLoai)
                .Select(gr => new DoanhThuTheoLoai { TenLoai = gr.Key, TienHang = gr.Sum(ct => ct.DonGia * ct.SoLuong) })
                .OrderByDescending(row => row.TienHang).ThenBy(row => row.TenLoai).ToList();
            model.TopSanPham = (
                from ct in Db.ChiTietDonHang
                where don.Any(dh => dh.MaDonHang == ct.MaDonHang)
                join bt in Db.BienTheSanPham on ct.MaSanPham equals bt.MaSanPham into lienKet
                from bt in lienKet.DefaultIfEmpty()
                join sp in Db.SanPham on ((int?)bt.MaSanPhamGoc ?? ct.MaSanPham) equals sp.MaSanPham
                group ct by new { sp.MaSanPham, sp.TenSanPham } into nhom
                orderby nhom.Sum(ct => (long)ct.SoLuong) descending, nhom.Key.MaSanPham
                select new BanChay
                {
                    MaSanPham = nhom.Key.MaSanPham,
                    Ten = nhom.Key.TenSanPham, SoLuong = nhom.Sum(ct => (long)ct.SoLuong),
                    TienHang = nhom.Sum(ct => ct.DonGia * ct.SoLuong)
                }).Take(10).ToList();
            return View(model);
        }
    }
}
