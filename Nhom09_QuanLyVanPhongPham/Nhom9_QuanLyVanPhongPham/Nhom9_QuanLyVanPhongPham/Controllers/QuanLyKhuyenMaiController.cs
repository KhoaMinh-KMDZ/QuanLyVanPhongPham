using System;
using System.Data;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class QuanLyKhuyenMaiController : AdminController
    {
        [HttpGet]
        public ActionResult Index()
        {
            return View(Db.KhuyenMai.AsNoTracking().OrderByDescending(row => row.NgayBatDau).ToList());
        }

        [HttpGet]
        public ActionResult Sua(int? id)
        {
            var thoiDiem = DateTime.Now;
            var km = id.HasValue ? Db.KhuyenMai.Find(id.Value) : new KhuyenMai
            {
                TrangThai = true, NgayBatDau = thoiDiem, NgayKetThuc = thoiDiem.AddDays(7)
            };
            if (km == null)
                return HttpNotFound();
            GanThongTin(id);
            return View(new KhuyenMaiNhap
            {
                TenKhuyenMai = km.TenKhuyenMai, MoTa = km.MoTa, PhanTramGiam = km.PhanTramGiam, TrangThai = km.TrangThai,
                NgayBatDau = km.NgayBatDau, NgayKetThuc = km.NgayKetThuc,
                MaSanPhamChon = Db.SanPhamKhuyenMai.Where(row => row.MaKhuyenMai == km.MaKhuyenMai)
                    .Select(row => row.MaSanPham).ToArray()
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Sua(int? id, KhuyenMaiNhap model)
        {
            if (model.PhanTramGiam.HasValue && (model.PhanTramGiam.Value < 0m || model.PhanTramGiam.Value > 100m
                || model.PhanTramGiam.Value != Math.Round(model.PhanTramGiam.Value, 2)))
                ModelState.AddModelError(nameof(model.PhanTramGiam), "Nhập mức giảm từ 0 đến 100, tối đa 2 chữ số thập phân.");
            if (model.NgayBatDau.HasValue && model.NgayKetThuc.HasValue && model.NgayKetThuc < model.NgayBatDau)
                ModelState.AddModelError(nameof(model.NgayKetThuc), "Ngày kết thúc phải từ thời điểm bắt đầu trở đi.");
            var ma = (model.MaSanPhamChon ?? new int[0]).Distinct().ToArray();

            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var km = id.HasValue ? Db.KhuyenMai.Find(id.Value) : new KhuyenMai();
                    if (km == null)
                        return HttpNotFound();
                    if (ma.Length > 0 && SanPhamGoc().Count(sp => ma.Contains(sp.MaSanPham)) != ma.Length)
                        ModelState.AddModelError(nameof(model.MaSanPhamChon), "Chọn sản phẩm gốc còn trong danh mục.");
                    if (ModelState.IsValid)
                    {
                        km.TenKhuyenMai = model.TenKhuyenMai.Trim();
                        km.MoTa = model.MoTa?.Trim();
                        km.PhanTramGiam = model.PhanTramGiam.Value;
                        km.NgayBatDau = model.NgayBatDau.Value;
                        km.NgayKetThuc = model.NgayKetThuc.Value;
                        km.TrangThai = model.TrangThai;
                        if (!id.HasValue)
                        {
                            Db.KhuyenMai.Add(km);
                            Db.SaveChanges();
                        }

                        var sanPhamGoc = SanPhamGoc();
                        var cu = Db.SanPhamKhuyenMai.Where(row => row.MaKhuyenMai == km.MaKhuyenMai
                            && sanPhamGoc.Any(sp => sp.MaSanPham == row.MaSanPham)).ToList();
                        Db.SanPhamKhuyenMai.RemoveRange(cu.Where(row => !ma.Contains(row.MaSanPham)));
                        foreach (var maSanPham in ma.Except(cu.Select(row => row.MaSanPham)))
                            Db.SanPhamKhuyenMai.Add(new SanPhamKhuyenMai { MaKhuyenMai = km.MaKhuyenMai, MaSanPham = maSanPham });

                        Db.SaveChanges();
                        giaoDich.Commit();
                        TempData["ThongBao"] = "Đã lưu khuyến mãi.";
                        return RedirectToAction("Index");
                    }
                }
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                ModelState.AddModelError("", "Khuyến mãi đang được cập nhật. Kiểm tra lại trước khi lưu.");
            }
            GanThongTin(id);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Xoa(int id)
        {
            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var km = Db.KhuyenMai.Find(id);
                    if (km == null)
                        return HttpNotFound();
                    Db.SanPhamKhuyenMai.RemoveRange(Db.SanPhamKhuyenMai.Where(row => row.MaKhuyenMai == id));
                    Db.SaveChanges();
                    Db.KhuyenMai.Remove(km);
                    Db.SaveChanges();
                    giaoDich.Commit();
                }
                TempData["ThongBao"] = "Đã xóa khuyến mãi.";
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Khuyến mãi đang được cập nhật. Hãy thử lại.";
            }
            return RedirectToAction("Index");
        }

        private IQueryable<SanPham> SanPhamGoc()
        {
            return Db.SanPham.AsNoTracking().Where(sp => !Db.BienTheSanPham.Any(bt => bt.MaSanPham == sp.MaSanPham));
        }

        private void GanThongTin(int? id)
        {
            ViewBag.MaKhuyenMai = id;
            ViewBag.SanPham = SanPhamGoc().OrderBy(row => row.TenSanPham).ToList();
        }
    }
}
