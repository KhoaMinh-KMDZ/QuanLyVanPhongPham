using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public abstract class CuaHangController : Controller
    {
        protected const string KhoaGio = "GioHang";
        protected const string KhoaBaoGia = "BaoGiaDatHang";
        protected readonly CuaHangDb Db = new CuaHangDb();
        private bool daDocTaiKhoan;
        private TaiKhoan taiKhoan;

        protected TaiKhoan TaiKhoanHienTai
        {
            get
            {
                if (!daDocTaiKhoan)
                {
                    daDocTaiKhoan = true;
                    if (User.Identity is FormsIdentity danhTinh && danhTinh.IsAuthenticated
                        && int.TryParse(danhTinh.Name, out var ma))
                    {
                        var tk = Db.TaiKhoan.AsNoTracking().SingleOrDefault(row => row.MaTaiKhoan == ma && row.TrangThai);
                        if (tk != null && string.Equals(danhTinh.Ticket.UserData, DauXacThuc(tk.MatKhauMaHoa), StringComparison.Ordinal))
                            taiKhoan = tk;
                        else
                            FormsAuthentication.SignOut();
                    }
                }
                return taiKhoan;
            }
        }

        protected static string DauXacThuc(string matKhauMaHoa)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(matKhauMaHoa)));
        }

        protected void HuyMaDatLai(int maTaiKhoan)
        {
            Db.Database.ExecuteSqlCommand(
                "UPDATE dbo.DatLaiMatKhau SET DaDung = 1 WHERE MaTaiKhoan = @p0 AND DaDung = 0", maTaiKhoan);
        }

        protected Dictionary<int, int> Gio => Session[KhoaGio] as Dictionary<int, int> ?? new Dictionary<int, int>();

        protected void LuuGio(Dictionary<int, int> gio)
        {
            Session[KhoaGio] = gio;
            Session.Remove(KhoaBaoGia);
        }

        protected void LamTrongGio()
        {
            Session.Remove(KhoaGio);
            Session.Remove(KhoaBaoGia);
        }

        protected ActionResult KiemTraQuyen(params QuyenTaiKhoan[] quyen)
        {
            var tk = TaiKhoanHienTai;
            if (tk == null)
            {
                FormsAuthentication.SignOut();
                return new HttpUnauthorizedResult();
            }

            return quyen.Contains(tk.Quyen) ? null : new HttpStatusCodeResult(HttpStatusCode.Forbidden);
        }

        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result != null || TaiKhoanHienTai?.CanDoiMatKhau != true)
                return;
            var action = context.ActionDescriptor.ActionName;
            if (this is TaiKhoanController && (string.Equals(action, "DoiMatKhau", StringComparison.OrdinalIgnoreCase)
                || string.Equals(action, "DangXuat", StringComparison.OrdinalIgnoreCase)))
                return;
            context.Result = RedirectToAction("DoiMatKhau", "TaiKhoan");
        }

        private const string KhoaDaXem = "SanPhamDaXem";

        private int[] DocMaDaXem()
        {
            var duLieu = Request.Cookies[KhoaDaXem]?.Value;
            if (string.IsNullOrEmpty(duLieu) || duLieu.Length > 100) return new int[0];
            return duLieu.Split(',').Select(chuoi => int.TryParse(chuoi, out var ma) ? ma : 0)
                .Where(ma => ma > 0).Distinct().Take(8).ToArray();
        }

        protected List<MatHang> DocDaXem(Services.DanhMucHang danhMuc, int? dangXem = null)
        {
            var ma = DocMaDaXem().Where(id => id != dangXem).ToList();
            if (dangXem.HasValue)
            {
                var moi = new[] { dangXem.Value }.Concat(ma).Take(8);
                Response.Cookies.Set(new HttpCookie(KhoaDaXem, string.Join(",", moi))
                {
                    HttpOnly = true, Expires = DateTime.UtcNow.AddDays(30), Secure = Request.IsSecureConnection,
                    Path = Url.Content("~/"), SameSite = SameSiteMode.Lax
                });
            }
            if (ma.Count == 0) return new List<MatHang>();
            var hang = danhMuc.DanhSachGoc.Where(sp => ma.Contains(sp.MaSanPham)).ToList();
            var tomTat = danhMuc.TomTat(hang.OrderBy(sp => ma.IndexOf(sp.MaSanPham)).ToList());
            new Services.ThongTinTheService(Db).BoSungThongTinThe(tomTat);
            return tomTat;
        }

        protected override void OnResultExecuting(ResultExecutingContext context)
        {
            if (context.Result is ViewResult)
            {
                ViewBag.TaiKhoanHienTai = TaiKhoanHienTai;
                if ((this is TrangChuController || this is SanPhamController || this is YeuThichController)
                    && TaiKhoanHienTai?.Quyen == QuyenTaiKhoan.KhachHang)
                {
                    var ma = TaiKhoanHienTai.MaTaiKhoan;
                    ViewBag.MaYeuThich = new HashSet<int>(Db.YeuThich.Where(row => row.MaTaiKhoan == ma)
                        .Select(row => row.MaSanPham).ToList());
                }
                var tatCaDanhMuc = Db.LoaiSanPham.AsNoTracking().OrderBy(loai => loai.ThuTu).ThenBy(loai => loai.TenLoai).ToList();
                var laKhuQuanTri = this is AdminController || this is QuanLyDonHangController
                    || this is KhoHangController || this is QuanLyHoTroController || this is HoSoQuanTriController;
                ViewBag.DanhMuc = laKhuQuanTri
                    ? tatCaDanhMuc
                    : Services.CauHinhDanhMucService.LocDanhMucHienThi(tatCaDanhMuc);
                ViewBag.CauHinhDanhMuc = Services.CauHinhDanhMucService.LayTatCa();
                if (TaiKhoanHienTai == null || TaiKhoanHienTai.Quyen == QuyenTaiKhoan.KhachHang)
                    ViewBag.GioXemNhanh = new Services.BangGia(Db).DocGio(Gio, DateTime.Now);
            }
            base.OnResultExecuting(context);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Db.Dispose();
            base.Dispose(disposing);
        }
    }
}
