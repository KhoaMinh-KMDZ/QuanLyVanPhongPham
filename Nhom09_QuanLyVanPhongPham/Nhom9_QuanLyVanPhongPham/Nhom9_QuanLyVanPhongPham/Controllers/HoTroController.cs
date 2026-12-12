using System;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class HoTroController : CuaHangController
    {
        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result == null)
                context.Result = KiemTraQuyen(QuyenTaiKhoan.KhachHang);
        }

        [HttpGet]
        public ActionResult Index()
        {
            var ht = new HoTroChatService().DocCuaKhach(TaiKhoanHienTai.MaTaiKhoan, danhDauDaDoc: true);
            return View(ht);
        }

        [HttpGet]
        public ActionResult TinNhan(bool moKhung = false)
        {
            var ht = new HoTroChatService().DocCuaKhach(TaiKhoanHienTai.MaTaiKhoan, danhDauDaDoc: moKhung);
            return Json(ChuyenDto(ht), JsonRequestBehavior.AllowGet);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GuiTin(string noiDung)
        {
            try
            {
                var ht = new HoTroChatService().KhachGuiTin(TaiKhoanHienTai, noiDung);
                if (Request.IsAjaxRequest())
                    return Json(new { thanhCong = true, hoiThoai = ChuyenDto(ht) });
                return RedirectToAction("Index");
            }
            catch (InvalidOperationException ex)
            {
                if (Request.IsAjaxRequest())
                {
                    Response.StatusCode = 400;
                    return Json(new { thanhCong = false, thongBao = ex.Message });
                }
                TempData["Loi"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        private static object ChuyenDto(HoiThoaiHoTro ht)
        {
            if (ht == null)
            {
                return new
                {
                    coHoiThoai = false,
                    maHoiThoai = 0,
                    daKetNoi = false,
                    dangChoKetNoi = false,
                    tenNhanVienPhuTrach = (string)null,
                    soDienThoaiNhanVien = (string)null,
                    khachChuaDoc = 0,
                    tinNhan = new object[0]
                };
            }
            var daKetNoi = ht.MaNhanVienPhuTrach.HasValue;
            var tinCuoiKhach = ht.TinNhan.LastOrDefault(m => m.Loai == "KhachHang");
            var tinCuoiHeThong = ht.TinNhan.LastOrDefault(m => m.Loai == "HeThong");
            var dangChoKetNoi = !daKetNoi && tinCuoiKhach != null
                && (tinCuoiHeThong == null || !tinCuoiHeThong.NoiDung.Contains("rời khỏi"));
            return new
            {
                coHoiThoai = true,
                maHoiThoai = ht.MaHoiThoai,
                daKetNoi = daKetNoi,
                dangChoKetNoi = dangChoKetNoi,
                tenNhanVienPhuTrach = ht.TenNhanVienPhuTrach,
                soDienThoaiNhanVien = ht.SoDienThoaiNhanVien,
                khachChuaDoc = ht.KhachChuaDoc,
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
