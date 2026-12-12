using System.Web.Mvc;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [AllowAnonymous]
    public class LoiController : Controller
    {
        public ActionResult KhongTimThay()
        {
            ThietLapPhanHoiLoi(404);
            return View();
        }

        public ActionResult KhongCoQuyen()
        {
            ThietLapPhanHoiLoi(403);
            return View();
        }

        public ActionResult LoiHeThong()
        {
            ThietLapPhanHoiLoi(500);
            return View();
        }

        private void ThietLapPhanHoiLoi(int maTrangThai)
        {
            ControllerContext.HttpContext.Items["DaXuLyLoi"] = true;
            Response.StatusCode = maTrangThai;
            Response.TrySkipIisCustomErrors = true;
        }
    }
}
