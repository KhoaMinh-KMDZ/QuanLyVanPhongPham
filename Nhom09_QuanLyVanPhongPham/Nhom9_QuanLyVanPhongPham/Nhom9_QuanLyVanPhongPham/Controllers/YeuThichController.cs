using System.Data;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class YeuThichController : CuaHangController
    {
        [HttpGet]
        public ActionResult Index()
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.KhachHang);
            if (loi != null) return loi;
            var ma = TaiKhoanHienTai.MaTaiKhoan;
            var danhMuc = new DanhMucHang(Db);
            var hang = (from yt in Db.YeuThich
                        join sp in Db.SanPham.AsNoTracking() on yt.MaSanPham equals sp.MaSanPham
                        where yt.MaTaiKhoan == ma
                        orderby yt.NgayThem descending, yt.MaSanPham
                        select sp).ToList();
            var maConBan = new System.Collections.Generic.HashSet<int>(
                danhMuc.DanhSachGoc.Where(sp => Db.YeuThich.Any(yt => yt.MaTaiKhoan == ma && yt.MaSanPham == sp.MaSanPham))
                    .Select(sp => sp.MaSanPham).ToList());
            var tomTat = danhMuc.TomTat(hang.Where(sp => maConBan.Contains(sp.MaSanPham)).ToList());
            ViewBag.YeuThichNgungBan = hang.Where(sp => !maConBan.Contains(sp.MaSanPham)).ToList();
            new ThongTinTheService(Db).BoSungThongTinThe(tomTat);
            return View(tomTat);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CapNhat(int id, bool yeuThich, string returnUrl)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.KhachHang);
            if (loi != null) return loi;
            const string loiCapNhat = "Chưa cập nhật được yêu thích. Hãy thử lại.";
            if (!ModelState.IsValid) return new HttpStatusCodeResult(400);
            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var ma = TaiKhoanHienTai.MaTaiKhoan;
                    var cu = Db.YeuThich.Find(ma, id);
                    if (yeuThich && !new DanhMucHang(Db).DanhSachGoc.Any(sp => sp.MaSanPham == id))
                        return HttpNotFound();
                    if (yeuThich && cu == null)
                        Db.YeuThich.Add(new YeuThich { MaTaiKhoan = ma, MaSanPham = id });
                    if (!yeuThich && cu != null)
                        Db.YeuThich.Remove(cu);
                    Db.SaveChanges();
                    giaoDich.Commit();
                }
            }
            catch (System.Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                if (Request.IsAjaxRequest()) return Json(new { thanhCong = false, thongBao = loiCapNhat });
                TempData["Loi"] = loiCapNhat;
                return RedirectToAction("Index");
            }
            if (Request.IsAjaxRequest()) return Json(new { thanhCong = true, yeuThich });
            return Url.IsLocalUrl(returnUrl) ? (ActionResult)Redirect(returnUrl) : RedirectToAction("Index");
        }
    }
}
