using System;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Data;
using System.IO;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Web.Mvc;
using System.Web.Security;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class TaiKhoanController : CuaHangController
    {
        private const int SoLanSaiToiDa = 5;
        private const string KhoaOtpQuenMatKhau = "QuenMatKhauOtp";
        private const string KhoaDoiMatKhauThanhCong = "DoiMatKhauOtpThanhCong";
        private const string LoiMa = "Liên kết đặt lại mật khẩu không hợp lệ. Hãy yêu cầu liên kết mới.";

        private sealed class PhienOtpQuenMatKhau
        {
            public int MaTaiKhoan { get; set; }
            public string TenDangNhap { get; set; }
            public string EmailChe { get; set; }
            public string MaOtp { get; set; }
            public DateTime HetHanUtc { get; set; }
            public bool DaXacThuc { get; set; }
            public int SoLanSai { get; set; }
        }

        [HttpGet]
        public ActionResult DangNhap(string returnUrl)
        {
            return View(new ViewModels.DangNhap { ReturnUrl = returnUrl });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DangNhap(ViewModels.DangNhap model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var ten = model.TenDangNhap.Trim();
            var khoa = "DangNhap:" + Request.UserHostAddress + "|" + ten.ToLowerInvariant();
            TaiKhoan taiKhoan;
            // Cùng một cặp tên/IP phải kiểm tra và cập nhật số lần sai theo thứ tự.
            lock (GioiHanThu.DongBo(khoa))
            {
                if (GioiHanThu.DaHetLuot(khoa, SoLanSaiToiDa))
                {
                    ModelState.AddModelError("", "Bạn đã thử đăng nhập quá nhiều lần. Vui lòng thử lại sau ít phút.");
                    return View(model);
                }

                taiKhoan = Db.TaiKhoan.SingleOrDefault(tk => tk.TenDangNhap == ten);
                if (taiKhoan != null && !taiKhoan.TrangThai)
                {
                    GioiHanThu.Ghi(khoa, SoLanSaiToiDa, 15, 10);
                    ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa bởi Quản trị viên và không thể đăng nhập.");
                    return View(model);
                }
                if (taiKhoan == null || !MatKhau.KiemTra(model.MatKhau, taiKhoan.MatKhauMaHoa))
                {
                    GioiHanThu.Ghi(khoa, SoLanSaiToiDa, 15, 10);
                    ModelState.AddModelError("", "Thông tin đăng nhập không hợp lệ.");
                    return View(model);
                }
                GioiHanThu.Xoa(khoa);
            }

            DangNhapTaiKhoan(taiKhoan, model.GhiNho);
            if (taiKhoan.CanDoiMatKhau)
                return RedirectToAction("DoiMatKhau");
            if (Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            switch (taiKhoan.Quyen)
            {
                case QuyenTaiKhoan.Admin: return RedirectToAction("Index", "QuanTri");
                case QuyenTaiKhoan.NhanVien: return RedirectToAction("Index", "QuanLyDonHang");
                default: return RedirectToAction("Index", "SanPham");
            }
        }

        [HttpGet]
        public ActionResult DangKy(string returnUrl)
        {
            return View(new ViewModels.DangKy { ReturnUrl = returnUrl });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DangKy(ViewModels.DangKy model)
        {
            if (model.MatKhau != null && model.MatKhau.Length < 8)
                ModelState.AddModelError("MatKhau", "Mật khẩu cần ít nhất 8 ký tự.");
            if (!ModelState.IsValid)
                return View(model);

            var taiKhoan = new TaiKhoan
            {
                TenDangNhap = model.TenDangNhap.Trim(),
                HoTen = model.HoTen.Trim(),
                Email = model.Email.Trim(),
                SoDienThoai = model.SoDienThoai?.Trim(),
                DiaChi = model.DiaChi?.Trim(),
                MatKhauMaHoa = MatKhau.Bam(model.MatKhau),
                TrangThai = true,
                VaiTro = false,
                NgayTao = DateTime.Now
            };
            Db.TaiKhoan.Add(taiKhoan);
            try
            {
                Db.SaveChanges();
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql
                && (sql.Number == 2601 || sql.Number == 2627))
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc email đã được sử dụng.");
                return View(model);
            }

            DangNhapTaiKhoan(taiKhoan);
            return Url.IsLocalUrl(model.ReturnUrl) ? (ActionResult)Redirect(model.ReturnUrl) : RedirectToAction("Index", "SanPham");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DangXuat()
        {
            FormsAuthentication.SignOut();
            Session.Remove(KhoaBaoGia);
            return RedirectToAction("Index", "SanPham");
        }

        [Authorize, HttpGet]
        public ActionResult HoSo()
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.KhachHang);
            if (loi != null) return loi;
            var tk = TaiKhoanHienTai;
            GanThongKeHoSo(tk.MaTaiKhoan);
            return View(new ViewModels.HoSoKhach { HoTen = tk.HoTen, SoDienThoai = tk.SoDienThoai, DiaChi = tk.DiaChi });
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public ActionResult HoSo(ViewModels.HoSoKhach model)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.KhachHang);
            if (loi != null) return loi;
            if (!ModelState.IsValid)
            {
                GanThongKeHoSo(TaiKhoanHienTai.MaTaiKhoan);
                return View(model);
            }

            var tk = Db.TaiKhoan.Find(TaiKhoanHienTai.MaTaiKhoan);
            tk.HoTen = model.HoTen.Trim();
            tk.SoDienThoai = model.SoDienThoai?.Trim();
            tk.DiaChi = model.DiaChi?.Trim();
            Db.SaveChanges();
            TempData["ThongBao"] = "Đã cập nhật hồ sơ.";
            return RedirectToAction("HoSo");
        }

        private void GanThongKeHoSo(int maTaiKhoan)
        {
            var mocGanDay = DateTime.Now.AddDays(-30);
            ViewBag.TongSoDon = Db.DonHang.Count(d => d.MaTaiKhoan == maTaiKhoan);
            ViewBag.SoDonGanDay = Db.DonHang.Count(d => d.MaTaiKhoan == maTaiKhoan && d.NgayDat >= mocGanDay);
        }

        [Authorize, HttpGet]
        public ActionResult DoiMatKhau()
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.KhachHang, QuyenTaiKhoan.NhanVien, QuyenTaiKhoan.Admin);
            return loi ?? View();
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public ActionResult DoiMatKhau(ViewModels.DoiMatKhau model)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.KhachHang, QuyenTaiKhoan.NhanVien, QuyenTaiKhoan.Admin);
            if (loi != null) return loi;
            if (!ModelState.IsValid) return View(model);

            var tk = Db.TaiKhoan.Find(TaiKhoanHienTai.MaTaiKhoan);
            if (!MatKhau.KiemTra(model.MatKhauCu, tk.MatKhauMaHoa))
            {
                ModelState.AddModelError(nameof(model.MatKhauCu), "Mật khẩu hiện tại chưa đúng.");
                return View(model);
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
                        return View(model);
                    }
                    HuyMaDatLai(tk.MaTaiKhoan);
                    giaoDich.Commit();
                }
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                ModelState.AddModelError("", "Thông tin tài khoản đang được cập nhật. Vui lòng thử lại.");
                return View(model);
            }

            tk.MatKhauMaHoa = hashMoi;
            var phienCu = ((FormsIdentity)User.Identity).Ticket;
            DangNhapTaiKhoan(tk, phienCu.IsPersistent, phienCu.Expiration);
            TempData["ThongBao"] = "Đã đổi mật khẩu.";
            return TaiKhoanHienTai.Quyen == QuyenTaiKhoan.KhachHang ? RedirectToAction("HoSo")
                : RedirectToAction("Index", TaiKhoanHienTai.Quyen == QuyenTaiKhoan.Admin ? "QuanTri" : "QuanLyDonHang");
        }

        [HttpGet]
        public ActionResult QuenMatKhau()
        {
            Session.Remove(KhoaOtpQuenMatKhau);
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult QuenMatKhau(string taiKhoan)
        {
            var ten = taiKhoan?.Trim();
            ViewBag.TaiKhoanNhap = ten;
            if (!GioiHanThu.Thu("QuenMatKhau:" + Request.UserHostAddress, 10))
            {
                ModelState.AddModelError("", "Bạn đã yêu cầu quá nhiều lần. Vui lòng thử lại sau ít phút.");
                return View();
            }
            if (string.IsNullOrEmpty(ten) || ten.Length > 150)
            {
                ModelState.AddModelError("", "Vui lòng nhập email hoặc tên đăng nhập hợp lệ.");
                return View();
            }

            var tk = Db.TaiKhoan.AsNoTracking().SingleOrDefault(row => row.TenDangNhap == ten)
                ?? Db.TaiKhoan.AsNoTracking().SingleOrDefault(row => row.Email == ten);
            if (tk == null)
            {
                ModelState.AddModelError("", "Không tìm thấy tài khoản khớp với email hoặc tên đăng nhập vừa nhập.");
                return View();
            }
            if (!tk.TrangThai)
            {
                ModelState.AddModelError("", "Tài khoản này đang bị khóa. Vui lòng liên hệ Quản trị viên để được hỗ trợ.");
                return View();
            }

            Session[KhoaOtpQuenMatKhau] = new PhienOtpQuenMatKhau
            {
                MaTaiKhoan = tk.MaTaiKhoan,
                TenDangNhap = tk.TenDangNhap,
                EmailChe = CheEmail(tk.Email),
                MaOtp = TaoMaOtp6So(),
                HetHanUtc = DateTime.UtcNow.AddMinutes(10),
                DaXacThuc = false,
                SoLanSai = 0
            };
            return RedirectToAction("XacThucOtp");
        }

        [HttpGet]
        public ActionResult XacThucOtp()
        {
            BaoVeTrangDatLai();
            var phien = Session[KhoaOtpQuenMatKhau] as PhienOtpQuenMatKhau;
            if (phien == null)
                return RedirectToAction("QuenMatKhau");

            ViewBag.TenDangNhap = phien.TenDangNhap;
            ViewBag.EmailChe = phien.EmailChe;
            ViewBag.MaOtpGiaLap = phien.MaOtp;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult XacThucOtp(string maOtp)
        {
            BaoVeTrangDatLai();
            var phien = Session[KhoaOtpQuenMatKhau] as PhienOtpQuenMatKhau;
            if (phien == null)
                return RedirectToAction("QuenMatKhau");

            ViewBag.TenDangNhap = phien.TenDangNhap;
            ViewBag.EmailChe = phien.EmailChe;
            ViewBag.MaOtpGiaLap = phien.MaOtp;

            if (DateTime.UtcNow > phien.HetHanUtc)
            {
                ModelState.AddModelError("", "Mã OTP đã hết hạn. Vui lòng bấm \"Gửi lại mã OTP\" để nhận mã mới.");
                return View();
            }
            if (phien.SoLanSai >= SoLanSaiToiDa)
            {
                ModelState.AddModelError("", "Bạn đã nhập sai mã OTP quá nhiều lần. Vui lòng yêu cầu mã OTP mới.");
                return View();
            }

            var maNhap = (maOtp ?? "").Trim();
            if (!string.Equals(maNhap, phien.MaOtp, StringComparison.Ordinal))
            {
                phien.SoLanSai++;
                ModelState.AddModelError("", "Mã OTP chưa chính xác. Vui lòng kiểm tra và thử lại.");
                return View();
            }

            phien.DaXacThuc = true;
            return RedirectToAction("DoiMatKhauOtp");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GuiLaiOtp()
        {
            var phien = Session[KhoaOtpQuenMatKhau] as PhienOtpQuenMatKhau;
            if (phien == null)
                return RedirectToAction("QuenMatKhau");

            phien.MaOtp = TaoMaOtp6So();
            phien.HetHanUtc = DateTime.UtcNow.AddMinutes(10);
            phien.DaXacThuc = false;
            phien.SoLanSai = 0;
            TempData["ThongBaoOtp"] = "Đã tạo mã OTP giả lập mới có hiệu lực trong 10 phút.";
            return RedirectToAction("XacThucOtp");
        }

        [HttpGet]
        public ActionResult DoiMatKhauOtp()
        {
            BaoVeTrangDatLai();
            var phien = Session[KhoaOtpQuenMatKhau] as PhienOtpQuenMatKhau;
            if (phien == null || !phien.DaXacThuc || DateTime.UtcNow > phien.HetHanUtc)
                return RedirectToAction("QuenMatKhau");

            ViewBag.TenDangNhap = phien.TenDangNhap;
            return View(new DatLaiMatKhauNhap());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DoiMatKhauOtp(DatLaiMatKhauNhap model)
        {
            BaoVeTrangDatLai();
            var phien = Session[KhoaOtpQuenMatKhau] as PhienOtpQuenMatKhau;
            if (phien == null || !phien.DaXacThuc || DateTime.UtcNow > phien.HetHanUtc)
                return RedirectToAction("QuenMatKhau");

            ViewBag.TenDangNhap = phien.TenDangNhap;
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var tk = Db.TaiKhoan.Find(phien.MaTaiKhoan);
                    if (tk == null || !tk.TrangThai)
                    {
                        ModelState.AddModelError("", "Tài khoản không còn hoạt động. Không thể đổi mật khẩu.");
                        return View(model);
                    }
                    tk.MatKhauMaHoa = MatKhau.Bam(model.MatKhauMoi);
                    tk.CanDoiMatKhau = false;
                    Db.SaveChanges();
                    HuyMaDatLai(tk.MaTaiKhoan);
                    giaoDich.Commit();
                }
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                ModelState.AddModelError("", "Hệ thống đang xử lý tài khoản này. Vui lòng thử lại.");
                return View(model);
            }

            FormsAuthentication.SignOut();
            Session.Remove(KhoaOtpQuenMatKhau);
            Session[KhoaDoiMatKhauThanhCong] = phien.TenDangNhap;
            return RedirectToAction("DoiMatKhauThanhCong");
        }

        [HttpGet]
        public ActionResult DoiMatKhauThanhCong()
        {
            var ten = Session[KhoaDoiMatKhauThanhCong] as string;
            if (string.IsNullOrEmpty(ten))
                return RedirectToAction("DangNhap");

            Session.Remove(KhoaDoiMatKhauThanhCong);
            ViewBag.TenDangNhap = ten;
            return View();
        }

        private static string TaoMaOtp6So()
        {
            var bytes = new byte[4];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(bytes);
            var so = BitConverter.ToUInt32(bytes, 0) % 900000 + 100000;
            return so.ToString(CultureInfo.InvariantCulture);
        }

        private static string CheEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "";
            var at = email.IndexOf('@');
            if (at <= 1)
                return email;
            var ten = email.Substring(0, at);
            var hien = ten.Length <= 2 ? ten.Substring(0, 1) : ten.Substring(0, 2);
            return hien + "***" + email.Substring(at);
        }

        private Uri DiaChiDatLai()
        {
            var goc = GuiThuService.CauHinh("ResetBaseUrl");
            if (!Uri.TryCreate(goc, UriKind.Absolute, out var urlGoc) || urlGoc.Scheme != Uri.UriSchemeHttps)
            {
                if (!Request.IsLocal || !string.IsNullOrWhiteSpace(GuiThuService.CauHinh("Host"))) return null;
                urlGoc = new UriBuilder("http", "localhost", Request.Url.Port).Uri;
            }
            return new Uri(urlGoc, Url.Action("DatLaiMatKhau", "TaiKhoan"));
        }

        private static void GuiMaDatLai(string ten, Uri diaChiDatLai)
        {
            string email;
            string ma;
            using (var db = new CuaHangDb())
            using (var giaoDich = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var tk = db.TaiKhoan.SingleOrDefault(row => row.TenDangNhap == ten && row.TrangThai)
                    ?? db.TaiKhoan.SingleOrDefault(row => row.Email == ten && row.TrangThai);
                if (tk == null || string.IsNullOrWhiteSpace(tk.Email)) return;
                email = tk.Email;
                var bytes = new byte[32];
                using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(bytes);
                ma = Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                var now = DateTime.UtcNow;
                foreach (var cu in db.DatLaiMatKhau.Where(row => row.MaTaiKhoan == tk.MaTaiKhoan && !row.DaDung))
                    cu.DaDung = true;
                db.DatLaiMatKhau.Add(new DatLaiMatKhau
                {
                    MaToken = BamMa(ma), MaTaiKhoan = tk.MaTaiKhoan, HetHan = now.AddMinutes(30)
                });
                db.SaveChanges();
                giaoDich.Commit();
            }
            var lienKet = new UriBuilder(diaChiDatLai) { Query = "ma=" + ma };
            GuiThuService.GuiDatLaiMatKhau(email, lienKet.Uri.AbsoluteUri);
        }

        [HttpGet]
        public ActionResult DatLaiMatKhau(string ma)
        {
            BaoVeTrangDatLai();
            var model = new DatLaiMatKhauNhap { Ma = ma };
            if (!GioiHanThu.Thu("XemMaDatLai:" + Request.UserHostAddress, 20) || DocMa(ma) == null)
                return MaKhongHopLe(model);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(DatLaiMatKhauNhap model)
        {
            BaoVeTrangDatLai();
            if (!GioiHanThu.Thu("DungMaDatLai:" + Request.UserHostAddress, 5))
                return MaKhongHopLe(model);
            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var token = DocMa(model.Ma);
                    if (token == null) return MaKhongHopLe(model);
                    var tk = Db.TaiKhoan.Find(token.MaTaiKhoan);
                    if (tk == null || !tk.TrangThai) return MaKhongHopLe(model);
                    if (!ModelState.IsValid) return View(model);

                    tk.MatKhauMaHoa = MatKhau.Bam(model.MatKhauMoi);
                    tk.CanDoiMatKhau = false;
                    Db.SaveChanges();
                    HuyMaDatLai(tk.MaTaiKhoan);
                    giaoDich.Commit();
                }
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                return MaKhongHopLe(model);
            }
            FormsAuthentication.SignOut();
            Session[KhoaDoiMatKhauThanhCong] = "tài khoản của bạn";
            return RedirectToAction("DoiMatKhauThanhCong");
        }

        private ActionResult MaKhongHopLe(DatLaiMatKhauNhap model)
        {
            ViewBag.MaKhongHopLe = true;
            ModelState.AddModelError("", LoiMa);
            return View(model);
        }

        private void BaoVeTrangDatLai()
        {
            Response.Cache.SetNoStore();
            Response.Headers["Referrer-Policy"] = "no-referrer";
        }

        private DatLaiMatKhau DocMa(string ma)
        {
            if (ma == null || ma.Length != 43 || !System.Text.RegularExpressions.Regex.IsMatch(ma, @"\A[A-Za-z0-9_-]+\z"))
                return null;
            var hash = BamMa(ma);
            var now = DateTime.UtcNow;
            return Db.DatLaiMatKhau.SingleOrDefault(row => row.MaToken == hash && !row.DaDung && row.HetHan > now
                && Db.TaiKhoan.Any(tk => tk.MaTaiKhoan == row.MaTaiKhoan && tk.TrangThai));
        }

        private static string BamMa(string ma)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(ma))).Replace("-", "");
        }

        private void DangNhapTaiKhoan(TaiKhoan taiKhoan, bool ghiNho = false, DateTime? hetHan = null)
        {
            Session.Remove(KhoaBaoGia);
            var ten = taiKhoan.MaTaiKhoan.ToString(CultureInfo.InvariantCulture);
            var now = DateTime.Now;
            var cookie = FormsAuthentication.GetAuthCookie(ten, ghiNho);
            var mocHetHan = hetHan ?? (ghiNho ? now.AddDays(14) : now.Add(FormsAuthentication.Timeout));
            var ticket = new FormsAuthenticationTicket(2, ten, now, mocHetHan, ghiNho,
                DauXacThuc(taiKhoan.MatKhauMaHoa), cookie.Path);
            cookie.Value = FormsAuthentication.Encrypt(ticket);
            if (ghiNho) cookie.Expires = ticket.Expiration;
            cookie.HttpOnly = true;
            Response.Cookies.Set(cookie);
        }
    }
}
