using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class ChatNoiBoController : CuaHangController
    {
        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result == null)
                context.Result = KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien);
        }

        [HttpGet]
        public ActionResult LayTin(bool moKhung = false)
        {
            var service = new ChatNoiBoService();
            int chuaDoc;
            int maDaDocTruoc;
            var tinNhan = service.LayDanhSachTin(TaiKhoanHienTai.MaTaiKhoan, moKhung, out chuaDoc, out maDaDocTruoc);
            var thanhVien = LayThanhVienNoiBo();

            return Json(TaoDuLieuJson(tinNhan, thanhVien, chuaDoc, maDaDocTruoc), JsonRequestBehavior.AllowGet);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GuiTin(string noiDung)
        {
            try
            {
                var thanhVien = LayThanhVienNoiBo();
                var service = new ChatNoiBoService();
                service.GuiTin(TaiKhoanHienTai, noiDung, thanhVien);

                int chuaDoc;
                int maDaDocTruoc;
                var tinNhan = service.LayDanhSachTin(TaiKhoanHienTai.MaTaiKhoan, true, out chuaDoc, out maDaDocTruoc);
                return Json(new
                {
                    thanhCong = true,
                    duLieu = TaoDuLieuJson(tinNhan, thanhVien, chuaDoc, maDaDocTruoc)
                });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { thanhCong = false, thongBao = ex.Message });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DanhDauDaDoc()
        {
            new ChatNoiBoService().DanhDauDaDoc(TaiKhoanHienTai.MaTaiKhoan);
            return Json(new { thanhCong = true });
        }

        private List<TaiKhoan> LayThanhVienNoiBo()
        {
            return Db.TaiKhoan.AsNoTracking()
                .Where(tk => tk.TrangThai && (tk.VaiTro || tk.LaNhanVien))
                .OrderByDescending(tk => tk.VaiTro)
                .ThenBy(tk => tk.HoTen)
                .ToList();
        }

        private object TaoDuLieuJson(IReadOnlyList<TinNhanNoiBo> tinNhan, IReadOnlyList<TaiKhoan> thanhVien, int chuaDoc, int maDaDocTruoc)
        {
            var maHienTai = TaiKhoanHienTai.MaTaiKhoan;
            var laAdmin = TaiKhoanHienTai.Quyen == QuyenTaiKhoan.Admin;
            var maMoiNhat = tinNhan.Count > 0 ? tinNhan[tinNhan.Count - 1].MaTinNhan : 0;

            return new
            {
                maTaiKhoanHienTai = maHienTai,
                tenDangNhapHienTai = TaiKhoanHienTai.TenDangNhap,
                laAdmin,
                chuaDoc,
                maDaDocTruoc,
                maMoiNhat,
                thanhVien = thanhVien
                    .Where(tv => tv.MaTaiKhoan != maHienTai)
                    .Select(tv => new
                    {
                        maTaiKhoan = tv.MaTaiKhoan,
                        tenDangNhap = tv.TenDangNhap,
                        hoTen = tv.HoTen,
                        vaiTro = tv.VaiTro ? "Quản trị viên" : "Nhân viên",
                        laAdmin = tv.VaiTro
                    }).ToList(),
                tinNhan = tinNhan.Select(t => new
                {
                    maTinNhan = t.MaTinNhan,
                    maNguoiGui = t.MaNguoiGui,
                    tenDangNhapGui = t.TenDangNhapGui,
                    tenNguoiGui = t.TenNguoiGui,
                    vaiTroGui = t.VaiTroGui == "Admin" ? "Quản trị viên" : "Nhân viên",
                    laAdminGui = t.VaiTroGui == "Admin",
                    laCuaToi = t.MaNguoiGui == maHienTai,
                    noiDung = t.NoiDung,
                    tagToi = t.MaNguoiDuocTag != null && t.MaNguoiDuocTag.Contains(maHienTai),
                    tenNguoiDuocTag = t.TenNguoiDuocTag ?? new List<string>(),
                    thoiGian = t.ThoiGian.ToString("HH:mm dd/MM")
                }).ToList()
            };
        }
    }
}
