using System;
using System.Data;
using System.Globalization;
using System.Web.Mvc;
using System.Web.Security;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class HoSoQuanTriController : CuaHangController
    {
        [HttpGet]
        public ActionResult Index()
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien);
            if (loi != null) return loi;

            return View(TaoTrang(TaiKhoanHienTai, null, null));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CapNhat([Bind(Prefix = "ThongTin")] HoSoQuanTriNhap model)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien);
            if (loi != null) return loi;

            if (!ModelState.IsValid)
                return View("Index", TaoTrang(TaiKhoanHienTai, model, null));

            var tk = Db.TaiKhoan.Find(TaiKhoanHienTai.MaTaiKhoan);
            if (tk == null || !tk.TrangThai)
                return new HttpUnauthorizedResult();

            tk.HoTen = model.HoTen.Trim();
            tk.SoDienThoai = string.IsNullOrWhiteSpace(model.SoDienThoai) ? null : model.SoDienThoai.Trim();
            Db.SaveChanges();
            TempData["ThongBao"] = "Đã cập nhật thông tin cá nhân.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DoiMatKhau([Bind(Prefix = "MatKhau")] DoiMatKhau model)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien);
            if (loi != null) return loi;

            if (!ModelState.IsValid)
                return View("Index", TaoTrang(TaiKhoanHienTai, null, model));

            var tk = Db.TaiKhoan.Find(TaiKhoanHienTai.MaTaiKhoan);
            if (tk == null || !tk.TrangThai)
                return new HttpUnauthorizedResult();

            if (!MatKhau.KiemTra(model.MatKhauCu, tk.MatKhauMaHoa))
            {
                ModelState.AddModelError("MatKhau.MatKhauCu", "Mật khẩu hiện tại chưa đúng.");
                return View("Index", TaoTrang(TaiKhoanHienTai, null, model));
            }

            var hashCu = tk.MatKhauMaHoa;
            var hashMoi = MatKhau.Bam(model.MatKhauMoi);
            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var updated = Db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.TaiKhoan SET MatKhauMaHoa = @p0, CanDoiMatKhau = 0 WHERE MaTaiKhoan = @p1 AND MatKhauMaHoa COLLATE Latin1_General_100_BIN2 = @p2 AND TrangThai = 1",
                        hashMoi, tk.MaTaiKhoan, hashCu);
                    if (updated != 1)
                    {
                        ModelState.AddModelError("", "Thông tin tài khoản đã thay đổi. Vui lòng thử lại.");
                        return View("Index", TaoTrang(TaiKhoanHienTai, null, model));
                    }
                    HuyMaDatLai(tk.MaTaiKhoan);
                    giaoDich.Commit();
                }
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                ModelState.AddModelError("", "Thông tin tài khoản đang được cập nhật. Vui lòng thử lại.");
                return View("Index", TaoTrang(TaiKhoanHienTai, null, model));
            }

            CapNhatCookieXacThuc(tk.MaTaiKhoan, hashMoi);
            TempData["ThongBao"] = "Đã đổi mật khẩu thành công. Các phiên đăng nhập cũ trên thiết bị khác đã bị thu hồi.";
            return RedirectToAction("Index");
        }

        private void CapNhatCookieXacThuc(int maTaiKhoan, string hashMoi)
        {
            var phienCu = ((FormsIdentity)User.Identity).Ticket;
            var ten = maTaiKhoan.ToString(CultureInfo.InvariantCulture);
            var now = DateTime.Now;
            var cookie = FormsAuthentication.GetAuthCookie(ten, phienCu.IsPersistent);
            var ticket = new FormsAuthenticationTicket(2, ten, now, phienCu.Expiration, phienCu.IsPersistent,
                DauXacThuc(hashMoi), cookie.Path);
            cookie.Value = FormsAuthentication.Encrypt(ticket);
            if (phienCu.IsPersistent) cookie.Expires = ticket.Expiration;
            cookie.HttpOnly = true;
            Response.Cookies.Set(cookie);
        }

        private static HoSoQuanTriTrang TaoTrang(TaiKhoan tk, HoSoQuanTriNhap thongTin, DoiMatKhau matKhau)
        {
            return new HoSoQuanTriTrang
            {
                TenDangNhap = tk.TenDangNhap,
                Email = tk.Email,
                LaAdmin = tk.Quyen == QuyenTaiKhoan.Admin,
                TenVaiTro = tk.Quyen == QuyenTaiKhoan.Admin ? "Quản trị viên" : "Nhân viên",
                NgayTao = tk.NgayTao,
                ThongTin = thongTin ?? new HoSoQuanTriNhap
                {
                    HoTen = tk.HoTen,
                    SoDienThoai = tk.SoDienThoai
                },
                MatKhau = matKhau ?? new DoiMatKhau()
            };
        }
    }
}
