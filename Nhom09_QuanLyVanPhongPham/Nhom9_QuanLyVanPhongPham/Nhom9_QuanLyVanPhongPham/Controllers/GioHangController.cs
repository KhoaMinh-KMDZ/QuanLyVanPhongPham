using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Services;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class GioHangController : CuaHangController
    {
        [HttpGet]
        public ActionResult Index()
        {
            return View(new BangGia(Db).DocGio(Gio, DateTime.Now));
        }

        [HttpGet]
        public ActionResult XemNhanh()
        {
            Response.Cache.SetNoStore();
            var tk = TaiKhoanHienTai;
            if (tk != null && tk.Quyen != Models.QuyenTaiKhoan.KhachHang)
                return new HttpStatusCodeResult(403);
            ViewBag.DanhMuc = Db.LoaiSanPham.AsNoTracking().ToList();
            return PartialView("_XemNhanh", new BangGia(Db).DocGio(Gio, DateTime.Now));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Them(int? maSanPham, int? soLuong, string returnUrl, bool muaNgay = false)
        {
            if (!maSanPham.HasValue || !soLuong.HasValue || soLuong <= 0)
                return KetQuaThem(false, "Chọn sản phẩm và nhập số lượng lớn hơn 0.", returnUrl);

            var gio = Gio;
            gio.TryGetValue(maSanPham.Value, out var dangCo);
            var moi = (long)dangCo + soLuong.Value;
            if ((!gio.ContainsKey(maSanPham.Value) && gio.Count >= 100)
                || !SoLuongHopLe(maSanPham.Value, moi))
                return KetQuaThem(false, "Sản phẩm không khả dụng, không đủ tồn kho hoặc giỏ đã đạt 100 dòng.", returnUrl);

            gio[maSanPham.Value] = (int)moi;
            LuuGio(gio);
            if (muaNgay)
                return RedirectToAction("DatHang", "DonHang");

            return KetQuaThem(true, "Đã thêm sản phẩm vào giỏ.", returnUrl);
        }

        private ActionResult KetQuaThem(bool thanhCong, string thongBao, string returnUrl)
        {
            if (Request.IsAjaxRequest())
            {
                var gio = new BangGia(Db).DocGio(Gio, DateTime.Now);
                Response.StatusCode = thanhCong ? 200 : 400;
                Response.TrySkipIisCustomErrors = true;
                return Json(new { soLuong = gio.TongSoLuong, tongTien = gio.TongTien, thongBao });
            }
            TempData[thanhCong ? "ThongBao" : "Loi"] = thongBao;
            return TiepTuc(returnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CapNhat(int? maSanPham, int? soLuong)
        {
            var gio = Gio;
            bool hopLe = maSanPham.HasValue && gio.ContainsKey(maSanPham.Value) && soLuong.HasValue
                && SoLuongHopLe(maSanPham.Value, soLuong.Value);
            if (hopLe)
            {
                gio[maSanPham.Value] = soLuong.Value;
                LuuGio(gio);
                if (!Request.IsAjaxRequest())
                    TempData["ThongBao"] = "Đã cập nhật giỏ hàng.";
            }
            else if (!Request.IsAjaxRequest())
            {
                TempData["Loi"] = "Nhập số lượng hợp lệ trong phạm vi tồn kho hoặc xóa dòng hàng.";
            }

            if (Request.IsAjaxRequest())
            {
                var gioDoc = new BangGia(Db).DocGio(gio, DateTime.Now);
                var dong = maSanPham.HasValue ? gioDoc.Dong.FirstOrDefault(d => d.MaSanPham == maSanPham.Value) : null;
                Response.StatusCode = hopLe ? 200 : 400;
                Response.TrySkipIisCustomErrors = true;
                return Json(new
                {
                    thanhCong = hopLe,
                    soLuong = gioDoc.TongSoLuong,
                    tongTien = gioDoc.TongTien,
                    soLuongDong = dong != null ? dong.SoLuong : 0,
                    thanhTienDong = dong != null ? dong.ThanhTien : 0m,
                    thongBao = hopLe ? "Đã cập nhật số lượng." : "Số lượng vượt quá khả dụng hiện tại."
                });
            }

            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Xoa(int? maSanPham)
        {
            var gio = Gio;
            if (maSanPham.HasValue && gio.Remove(maSanPham.Value))
                LuuGio(gio);

            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult XoaTatCa()
        {
            LamTrongGio();
            TempData["ThongBao"] = "Đã xóa toàn bộ sản phẩm trong giỏ.";
            return RedirectToAction("Index");
        }

        private bool SoLuongHopLe(int maSanPham, long soLuong)
        {
            var bangGia = new BangGia(Db).LayMatHang(new[] { maSanPham }, DateTime.Now);
            return bangGia.TryGetValue(maSanPham, out var matHang) && soLuong > 0 && soLuong <= matHang.SoLuongTon;
        }

        private ActionResult TiepTuc(string returnUrl)
        {
            return Url.IsLocalUrl(returnUrl) ? (ActionResult)Redirect(returnUrl) : RedirectToAction("Index");
        }
    }
}
