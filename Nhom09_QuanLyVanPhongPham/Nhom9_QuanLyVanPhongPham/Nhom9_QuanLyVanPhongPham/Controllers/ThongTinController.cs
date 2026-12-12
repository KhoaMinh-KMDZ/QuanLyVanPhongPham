using System.Web.Configuration;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Services;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [AllowAnonymous]
    public class ThongTinController : CuaHangController
    {
        public ActionResult GioiThieu()
        {
            return View();
        }

        public ActionResult LienHe()
        {
            ViewBag.DiaChi = DocCauHinh("CuaHang:DiaChi");
            ViewBag.Hotline = DocCauHinh("CuaHang:Hotline");
            ViewBag.Email = DocCauHinh("CuaHang:Email");
            return View();
        }

        public ActionResult ChinhSachGiaoHang()
        {
            ViewBag.PhiVanChuyen = DonHangService.PhiTieuChuan;
            ViewBag.MienPhiTu = DonHangService.MienPhiTu;
            return View();
        }

        public ActionResult ChinhSachDoiTra()
        {
            return View();
        }

        private static string DocCauHinh(string khoa)
        {
            var giaTri = WebConfigurationManager.AppSettings[khoa];
            return string.IsNullOrWhiteSpace(giaTri) ? "Chưa cập nhật" : giaTri.Trim();
        }
    }
}
