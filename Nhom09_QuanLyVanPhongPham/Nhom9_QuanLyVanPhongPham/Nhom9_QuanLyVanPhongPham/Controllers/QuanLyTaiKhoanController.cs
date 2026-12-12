using System;
using System.Data;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class QuanLyTaiKhoanController : AdminController
    {
        [HttpGet]
        public ActionResult Index(string tuKhoa, string quyen, string trangThai)
        {
            var tk = Db.TaiKhoan.AsNoTracking().AsQueryable();
            tuKhoa = tuKhoa?.Trim();
            if (!string.IsNullOrEmpty(tuKhoa))
                tk = tk.Where(row => row.TenDangNhap.Contains(tuKhoa) || row.HoTen.Contains(tuKhoa) || row.Email.Contains(tuKhoa));

            if (trangThai == "hoat-dong")
                tk = tk.Where(row => row.TrangThai);
            else if (trangThai == "da-khoa")
                tk = tk.Where(row => !row.TrangThai);
            else
                trangThai = null;

            var tongTatCa = tk.Count();
            var soAdmin = tk.Count(row => row.VaiTro);
            var soNhanVien = tk.Count(row => !row.VaiTro && row.LaNhanVien);
            var soKhachHang = tk.Count(row => !row.VaiTro && !row.LaNhanVien);

            switch (quyen)
            {
                case "admin":
                    tk = tk.Where(row => row.VaiTro);
                    break;
                case "nhan-vien":
                    tk = tk.Where(row => !row.VaiTro && row.LaNhanVien);
                    break;
                case "khach-hang":
                    tk = tk.Where(row => !row.VaiTro && !row.LaNhanVien);
                    break;
                default:
                    quyen = null;
                    break;
            }

            var danhSach = tk
                .OrderByDescending(row => row.VaiTro)
                .ThenByDescending(row => row.LaNhanVien)
                .ThenBy(row => row.TenDangNhap)
                .ToList()
                .Select(Trang)
                .ToList();
            var maKhach = danhSach.Where(row => row.Quyen == QuyenTaiKhoan.KhachHang)
                .Select(row => row.MaTaiKhoan).ToArray();
            if (maKhach.Length > 0)
            {
                var thongKe = Db.DonHang.Where(don => maKhach.Contains(don.MaTaiKhoan))
                    .GroupBy(don => don.MaTaiKhoan)
                    .Select(nhom => new
                    {
                        MaTaiKhoan = nhom.Key,
                        SoDon = nhom.Count(),
                        TongDaMua = nhom.Sum(don => don.TrangThai == TrangThaiDonHang.HoanThanh ? don.TongTien : 0m)
                    })
                    .ToDictionary(row => row.MaTaiKhoan);
                foreach (var khach in danhSach)
                {
                    if (thongKe.TryGetValue(khach.MaTaiKhoan, out var soLieu))
                    {
                        khach.SoDon = soLieu.SoDon;
                        khach.TongDaMua = soLieu.TongDaMua;
                    }
                }
            }

            return View(new DanhSachTaiKhoanQuanTri
            {
                TaiKhoan = danhSach,
                TuKhoa = tuKhoa,
                Quyen = quyen,
                TrangThai = trangThai,
                MaHienTai = TaiKhoanHienTai.MaTaiKhoan,
                TongTatCa = tongTatCa,
                SoAdmin = soAdmin,
                SoNhanVien = soNhanVien,
                SoKhachHang = soKhachHang
            });
        }

        [HttpGet]
        public ActionResult Them()
        {
            return View(new TaiKhoanQuanTriNhap { Quyen = QuyenTaiKhoan.NhanVien });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Them(TaiKhoanQuanTriNhap model)
        {
            if (model.Quyen != QuyenTaiKhoan.NhanVien && model.Quyen != QuyenTaiKhoan.KhachHang)
                ModelState.AddModelError(nameof(model.Quyen), "Chọn vai trò Nhân viên hoặc Khách hàng.");
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    if (!ConQuyenAdmin())
                        return new HttpStatusCodeResult(403);

                    Db.TaiKhoan.Add(new TaiKhoan
                    {
                        TenDangNhap = model.TenDangNhap.Trim(), HoTen = model.HoTen.Trim(),
                        Email = model.Email.Trim(), SoDienThoai = model.SoDienThoai.Trim(),
                        MatKhauMaHoa = MatKhau.Bam(model.MatKhauTam), VaiTro = false,
                        LaNhanVien = model.Quyen == QuyenTaiKhoan.NhanVien, CanDoiMatKhau = true,
                        TrangThai = true, NgayTao = DateTime.Now
                    });
                    Db.SaveChanges();
                    giaoDich.Commit();
                }
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql
                && (sql.Number == 2601 || sql.Number == 2627))
            {
                ModelState.AddModelError("", "Không thể tạo tài khoản với tên đăng nhập hoặc email này.");
                return View(model);
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                ModelState.AddModelError("", "Chưa thể tạo tài khoản. Hãy thử lại.");
                return View(model);
            }

            TempData["ThongBao"] = "Đã tạo tài khoản.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult Sua(int id)
        {
            var tk = Db.TaiKhoan.Find(id);
            if (tk == null)
                return HttpNotFound();
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            ViewBag.MatKhauTam = TempData["MatKhauTam_" + id] as string;
            ViewBag.LaMinh = id == TaiKhoanHienTai.MaTaiKhoan;
            return View(Trang(tk));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Sua(int id, QuyenTaiKhoan? quyen, bool trangThai)
        {
            var maAdmin = TaiKhoanHienTai.MaTaiKhoan;
            if (!quyen.HasValue || !Enum.IsDefined(typeof(QuyenTaiKhoan), quyen.Value) || !ModelState.IsValid)
            {
                TempData["Loi"] = "Vai trò hoặc trạng thái không hợp lệ.";
                return RedirectToAction("Sua", new { id });
            }

            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    if (!ConQuyenAdmin())
                        return new HttpStatusCodeResult(403);

                    var tk = Db.TaiKhoan.Find(id);
                    if (tk == null)
                        return HttpNotFound();
                    if (tk.VaiTro && tk.TrangThai && (quyen != QuyenTaiKhoan.Admin || !trangThai)
                        && !Db.TaiKhoan.Any(row => row.MaTaiKhoan != id && row.VaiTro && row.TrangThai))
                    {
                        TempData["Loi"] = "Phải giữ ít nhất một tài khoản admin đang hoạt động.";
                        return RedirectToAction("Sua", new { id });
                    }
                    if (maAdmin == id && (quyen != QuyenTaiKhoan.Admin || !trangThai))
                    {
                        TempData["Loi"] = "Bạn không thể tự hạ quyền hoặc khóa tài khoản đang đăng nhập.";
                        return RedirectToAction("Sua", new { id });
                    }
                    tk.VaiTro = quyen == QuyenTaiKhoan.Admin;
                    tk.LaNhanVien = quyen == QuyenTaiKhoan.NhanVien;
                    tk.TrangThai = trangThai;
                    Db.SaveChanges();
                    giaoDich.Commit();
                }
                TempData["ThongBao"] = "Đã cập nhật tài khoản.";
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Tài khoản đang được cập nhật. Kiểm tra lại trước khi lưu.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ChuyenTrangThai(int id, bool khoa, string quayVe = null)
        {
            var maAdmin = TaiKhoanHienTai.MaTaiKhoan;
            try
            {
                string tenTaiKhoan;
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    if (!ConQuyenAdmin())
                        return new HttpStatusCodeResult(403);

                    var tk = Db.TaiKhoan.Find(id);
                    if (tk == null)
                        return HttpNotFound();
                    if (maAdmin == id && khoa)
                    {
                        TempData["Loi"] = "Bạn không thể tự khóa tài khoản đang đăng nhập.";
                        return quayVe == "sua" ? RedirectToAction("Sua", new { id }) : RedirectToAction("Index");
                    }
                    if (khoa && tk.VaiTro && tk.TrangThai
                        && !Db.TaiKhoan.Any(row => row.MaTaiKhoan != id && row.VaiTro && row.TrangThai))
                    {
                        TempData["Loi"] = "Phải giữ ít nhất một tài khoản admin đang hoạt động.";
                        return quayVe == "sua" ? RedirectToAction("Sua", new { id }) : RedirectToAction("Index");
                    }

                    tk.TrangThai = !khoa;
                    tenTaiKhoan = tk.TenDangNhap;
                    Db.SaveChanges();
                    if (khoa)
                        HuyMaDatLai(tk.MaTaiKhoan);
                    giaoDich.Commit();
                }

                TempData["ThongBao"] = khoa
                    ? "Đã khóa tài khoản \"" + tenTaiKhoan + "\". Tài khoản này đã bị chặn đăng nhập ngay lập tức."
                    : "Đã mở khóa tài khoản \"" + tenTaiKhoan + "\".";
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Tài khoản đang được cập nhật. Vui lòng thử lại.";
            }

            return quayVe == "sua" ? RedirectToAction("Sua", new { id }) : RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(int id)
        {
            var duLieu = new byte[18];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(duLieu);
            var matKhau = "Aa1!" + Convert.ToBase64String(duLieu);
            var maBam = MatKhau.Bam(matKhau);

            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    if (!ConQuyenAdmin())
                        return new HttpStatusCodeResult(403);
                    var tk = Db.TaiKhoan.Find(id);
                    if (tk == null)
                        return HttpNotFound();
                    tk.MatKhauMaHoa = maBam;
                    tk.CanDoiMatKhau = true;
                    Db.SaveChanges();
                    HuyMaDatLai(tk.MaTaiKhoan);
                    giaoDich.Commit();
                }
                TempData["MatKhauTam_" + id] = matKhau;
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Chưa thể đặt lại mật khẩu. Hãy thử lại.";
            }
            return RedirectToAction("Sua", new { id });
        }

        private bool ConQuyenAdmin()
        {
            var maAdmin = TaiKhoanHienTai.MaTaiKhoan;
            return Db.TaiKhoan.Any(row => row.MaTaiKhoan == maAdmin && row.VaiTro && row.TrangThai);
        }

        private static TaiKhoanQuanTri Trang(TaiKhoan tk)
        {
            return new TaiKhoanQuanTri
            {
                MaTaiKhoan = tk.MaTaiKhoan, TenDangNhap = tk.TenDangNhap, HoTen = tk.HoTen,
                Email = tk.Email, Quyen = tk.Quyen, TrangThai = tk.TrangThai
            };
        }
    }
}
