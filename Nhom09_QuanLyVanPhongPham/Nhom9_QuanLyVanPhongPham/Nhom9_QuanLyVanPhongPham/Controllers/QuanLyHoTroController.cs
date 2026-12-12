using System;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class QuanLyHoTroController : CuaHangController
    {
        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result == null)
                context.Result = KiemTraQuyen(QuyenTaiKhoan.NhanVien);
        }

        [HttpGet]
        public ActionResult Index(int? id)
        {
            var service = new HoTroChatService();
            var danhSach = service.DanhSachChoNhanVien();
            HoiThoaiHoTro dangChon = null;
            if (id.HasValue)
                dangChon = service.DocChoNhanVien(id.Value, TaiKhoanHienTai.MaTaiKhoan);
            else if (danhSach.Count > 0)
                dangChon = service.DocChoNhanVien(danhSach[0].MaHoiThoai, TaiKhoanHienTai.MaTaiKhoan);

            ViewBag.DanhSachHoiThoai = danhSach;
            ViewBag.MaNhanVienHienTai = TaiKhoanHienTai.MaTaiKhoan;
            return View(dangChon);
        }

        [HttpGet]
        public ActionResult DanhSach()
        {
            var maNv = TaiKhoanHienTai.MaTaiKhoan;
            var list = new HoTroChatService().DanhSachChoNhanVien().Select(x => ChuyenTomTat(x, maNv)).ToList();
            return Json(new { danhSach = list }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult ChiTiet(int id)
        {
            var maNv = TaiKhoanHienTai.MaTaiKhoan;
            var ht = new HoTroChatService().DocChoNhanVien(id, maNv);
            if (ht == null) return HttpNotFound();
            return Json(ChuyenChiTiet(ht, maNv), JsonRequestBehavior.AllowGet);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult TiepNhan(int id)
        {
            try
            {
                var ht = new HoTroChatService().TiepNhan(id, TaiKhoanHienTai);
                if (Request.IsAjaxRequest())
                    return Json(new { thanhCong = true, hoiThoai = ChuyenChiTiet(ht, TaiKhoanHienTai.MaTaiKhoan) });
                TempData["ThongBao"] = "Bạn đã kết nối hỗ trợ khách hàng " + ht.TenKhachHang + ".";
                return RedirectToAction("Index", new { id });
            }
            catch (InvalidOperationException ex)
            {
                if (Request.IsAjaxRequest())
                {
                    Response.StatusCode = 400;
                    return Json(new { thanhCong = false, thongBao = ex.Message });
                }
                TempData["Loi"] = ex.Message;
                return RedirectToAction("Index", new { id });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GuiTin(int id, string noiDung)
        {
            try
            {
                var ht = new HoTroChatService().NhanVienGuiTin(id, TaiKhoanHienTai, noiDung);
                if (Request.IsAjaxRequest())
                    return Json(new { thanhCong = true, hoiThoai = ChuyenChiTiet(ht, TaiKhoanHienTai.MaTaiKhoan) });
                return RedirectToAction("Index", new { id });
            }
            catch (InvalidOperationException ex)
            {
                if (Request.IsAjaxRequest())
                {
                    Response.StatusCode = 400;
                    return Json(new { thanhCong = false, thongBao = ex.Message });
                }
                TempData["Loi"] = ex.Message;
                return RedirectToAction("Index", new { id });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ThoatChat(int id)
        {
            try
            {
                var ht = new HoTroChatService().ThoatChat(id, TaiKhoanHienTai);
                if (Request.IsAjaxRequest())
                    return Json(new { thanhCong = true, hoiThoai = ChuyenChiTiet(ht, TaiKhoanHienTai.MaTaiKhoan) });
                TempData["ThongBao"] = "Đã thoát khỏi đoạn chat với khách hàng " + ht.TenKhachHang + ".";
                return RedirectToAction("Index", new { id });
            }
            catch (InvalidOperationException ex)
            {
                if (Request.IsAjaxRequest())
                {
                    Response.StatusCode = 400;
                    return Json(new { thanhCong = false, thongBao = ex.Message });
                }
                TempData["Loi"] = ex.Message;
                return RedirectToAction("Index", new { id });
            }
        }

        private static object ChuyenTomTat(HoiThoaiHoTro x, int maNv)
        {
            var tinCuoi = x.TinNhan.LastOrDefault();
            return new
            {
                maHoiThoai = x.MaHoiThoai,
                tenKhachHang = x.TenKhachHang,
                soDienThoaiKhach = x.SoDienThoaiKhach,
                maNhanVienPhuTrach = x.MaNhanVienPhuTrach,
                tenNhanVienPhuTrach = x.TenNhanVienPhuTrach,
                laCuaToi = x.MaNhanVienPhuTrach == maNv,
                nhanVienChuaDoc = x.NhanVienChuaDoc,
                tinCuoi = tinCuoi != null ? tinCuoi.NoiDung : "",
                capNhatLuc = x.CapNhatLuc.ToString("HH:mm dd/MM")
            };
        }

        private static object ChuyenChiTiet(HoiThoaiHoTro ht, int maNv)
        {
            return new
            {
                maHoiThoai = ht.MaHoiThoai,
                tenKhachHang = ht.TenKhachHang,
                soDienThoaiKhach = ht.SoDienThoaiKhach,
                maNhanVienPhuTrach = ht.MaNhanVienPhuTrach,
                tenNhanVienPhuTrach = ht.TenNhanVienPhuTrach,
                laCuaToi = ht.MaNhanVienPhuTrach == maNv,
                capNhatLuc = ht.CapNhatLuc.ToString("HH:mm dd/MM"),
                tinNhan = ht.TinNhan.Select(m => new
                {
                    maTinNhan = m.MaTinNhan,
                    loai = m.Loai,
                    tenNguoiGui = m.TenNguoiGui,
                    noiDung = m.NoiDung,
                    thoiGian = m.ThoiGian.ToString("HH:mm dd/MM")
                }).ToList()
            };
        }
    }
}
