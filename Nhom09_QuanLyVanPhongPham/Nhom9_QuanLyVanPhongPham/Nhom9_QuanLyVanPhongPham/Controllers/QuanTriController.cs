using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public abstract class AdminController : CuaHangController
    {
        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result == null)
                context.Result = KiemTraQuyen(QuyenTaiKhoan.Admin);
        }

        internal static string ChuanHoaTuKhoa(string tuKhoa)
        {
            if (string.IsNullOrWhiteSpace(tuKhoa))
                return string.Empty;
            var ketQua = new StringBuilder(tuKhoa.Length);
            foreach (var kyTu in tuKhoa.Normalize(NormalizationForm.FormD))
            {
                if (char.GetUnicodeCategory(kyTu) == UnicodeCategory.NonSpacingMark)
                    continue;
                var chuThuong = char.ToLowerInvariant(kyTu);
                ketQua.Append(chuThuong == 'đ' ? 'd' : chuThuong);
            }
            return ketQua.ToString();
        }
    }

    public class QuanTriController : AdminController
    {
        [HttpGet]
        public ActionResult Index()
        {
            var homNay = DateTime.Today;
            var dauThang = new DateTime(homNay.Year, homNay.Month, 1);
            var dau7Ngay = homNay.AddDays(-6);
            var den = homNay.AddDays(1);

            var donHoanThanh = Db.DonHang.AsNoTracking()
                .Where(row => row.TrangThai == TrangThaiDonHang.HoanThanh && row.NgayHoanThanh < den);

            var donHomNay = donHoanThanh.Where(row => row.NgayHoanThanh >= homNay);
            var donThang = donHoanThanh.Where(row => row.NgayHoanThanh >= dauThang);

            var doanhThu7NgayThuc = donHoanThanh
                .Where(row => row.NgayHoanThanh >= dau7Ngay)
                .GroupBy(row => new
                {
                    row.NgayHoanThanh.Value.Year,
                    row.NgayHoanThanh.Value.Month,
                    row.NgayHoanThanh.Value.Day
                })
                .Select(gr => new
                {
                    gr.Key.Year,
                    gr.Key.Month,
                    gr.Key.Day,
                    SoDon = gr.Count(),
                    TongTien = gr.Sum(row => row.TongTien)
                })
                .ToList()
                .ToDictionary(
                    row => new DateTime(row.Year, row.Month, row.Day),
                    row => new DongDoanhThu
                    {
                        Ky = new DateTime(row.Year, row.Month, row.Day),
                        SoDon = row.SoDon,
                        TongTien = row.TongTien
                    });

            var chuoi7Ngay = new List<DongDoanhThu>(7);
            for (var ngay = dau7Ngay; ngay <= homNay; ngay = ngay.AddDays(1))
            {
                chuoi7Ngay.Add(doanhThu7NgayThuc.TryGetValue(ngay, out var dong)
                    ? dong
                    : new DongDoanhThu { Ky = ngay, SoDon = 0, TongTien = 0m });
            }

            var ganHet = Db.SanPham.AsNoTracking()
                .Where(sp => sp.TrangThai && sp.SoLuongTon <= QuanLyKho.NguongSapHet
                    && !Db.BienTheSanPham.Any(row => row.MaSanPhamGoc == sp.MaSanPham));

            var top = Db.ChiTietDonHang.AsNoTracking()
                .Where(row => row.DonHang.TrangThai == TrangThaiDonHang.HoanThanh)
                .GroupBy(row => new { row.MaSanPham, row.SanPham.TenSanPham })
                .Select(gr => new BanChay { Ten = gr.Key.TenSanPham, SoLuong = gr.Sum(row => (long)row.SoLuong) })
                .OrderByDescending(row => row.SoLuong).ThenBy(row => row.Ten)
                .Take(5).ToList();

            var donCanXuLy = Db.DonHang.AsNoTracking()
                .Where(row => row.TrangThai == TrangThaiDonHang.ChoXacNhan || row.TrangThai == TrangThaiDonHang.DaXacNhan)
                .OrderBy(row => row.TrangThai == TrangThaiDonHang.ChoXacNhan ? 0 : 1)
                .ThenByDescending(row => row.NgayDat)
                .ThenByDescending(row => row.MaDonHang)
                .Take(6)
                .ToList();

            return View(new TongQuanQuanTri
            {
                DoanhThuHomNay = donHomNay.Sum(row => (decimal?)row.TongTien) ?? 0m,
                SoDonHomNay = donHomNay.Count(),
                DoanhThuThang = donThang.Sum(row => (decimal?)row.TongTien) ?? 0m,
                SoDonThang = donThang.Count(),
                KyHomNay = homNay.ToString("dd/MM/yyyy"),
                KyThang = $"{dauThang:dd/MM} – {homNay:dd/MM/yyyy}",
                ChoXuLy = Db.DonHang.Count(row => row.TrangThai == TrangThaiDonHang.ChoXacNhan),
                DaXacNhan = Db.DonHang.Count(row => row.TrangThai == TrangThaiDonHang.DaXacNhan),
                SapHet = ganHet.Count(),
                HetHang = ganHet.Count(row => row.SoLuongTon == 0),
                HangSapHet = ganHet.Include(sp => sp.Loai)
                    .OrderBy(row => row.SoLuongTon).ThenBy(row => row.MaSanPham)
                    .Take(8).ToList(),
                BanChay = top,
                DonCanXuLy = donCanXuLy,
                DoanhThu7Ngay = chuoi7Ngay
            });
        }
    }
}
