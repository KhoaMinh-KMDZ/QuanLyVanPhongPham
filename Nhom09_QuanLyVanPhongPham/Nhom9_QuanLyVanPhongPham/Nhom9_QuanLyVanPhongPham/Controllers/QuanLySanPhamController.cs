using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class QuanLySanPhamController : CuaHangController
    {
        private const int SoSanPhamMoiTrang = 20;

        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result != null)
                return;
            var chiXem = string.Equals(context.ActionDescriptor.ActionName, nameof(Index), StringComparison.OrdinalIgnoreCase)
                && string.Equals(context.HttpContext.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase);
            context.Result = chiXem ? KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien)
                : KiemTraQuyen(QuyenTaiKhoan.Admin);
        }

        [HttpGet]
        public ActionResult Index(string tuKhoa, int? maLoai, string trangThai, string sapXep, int trang = 1, bool xuatCsv = false)
        {
            IQueryable<SanPham> hang = Db.SanPham.AsNoTracking();
            tuKhoa = tuKhoa?.Trim();
            if (!string.IsNullOrEmpty(tuKhoa))
            {
                var maChuoi = tuKhoa.StartsWith("#") ? tuKhoa.Substring(1).Trim() : tuKhoa;
                var tuKhoaKhongDau = AdminController.ChuanHoaTuKhoa(tuKhoa);
                if (int.TryParse(maChuoi, out var maTim) && maTim > 0)
                {
                    hang = hang.Where(sp => sp.MaSanPham == maTim
                        || sp.TenSanPham.Contains(tuKhoa)
                        || (tuKhoaKhongDau.Length > 0 && sp.TenTimKiem.Contains(tuKhoaKhongDau)));
                }
                else if (tuKhoaKhongDau.Length > 0)
                {
                    hang = hang.Where(sp => sp.TenSanPham.Contains(tuKhoa) || sp.TenTimKiem.Contains(tuKhoaKhongDau));
                }
                else
                {
                    hang = hang.Where(sp => sp.TenSanPham.Contains(tuKhoa));
                }
            }

            if (maLoai.HasValue)
                hang = hang.Where(sp => sp.MaLoai == maLoai.Value);

            switch (trangThai)
            {
                case "dang-ban":
                    hang = hang.Where(sp => sp.TrangThai);
                    break;
                case "ngung-ban":
                    hang = hang.Where(sp => !sp.TrangThai);
                    break;
                default:
                    trangThai = null;
                    break;
            }

            var hangKemTon = hang.Select(sp => new
            {
                SanPham = sp,
                Loai = sp.Loai,
                SoBienThe = Db.BienTheSanPham.Count(bt => bt.MaSanPhamGoc == sp.MaSanPham),
                TongTon = (from bt in Db.BienTheSanPham
                           join con in Db.SanPham on bt.MaSanPham equals con.MaSanPham
                           where bt.MaSanPhamGoc == sp.MaSanPham
                           select (long?)con.SoLuongTon).Sum() ?? sp.SoLuongTon
            });
            var sapXepHang = hangKemTon.OrderBy(row => row.SanPham.MaSanPham);
            switch (sapXep)
            {
                case "ten-az":
                    sapXepHang = hangKemTon.OrderBy(row => row.SanPham.TenSanPham).ThenBy(row => row.SanPham.MaSanPham);
                    break;
                case "moi-nhat":
                    sapXepHang = hangKemTon.OrderByDescending(row => row.SanPham.MaSanPham);
                    break;
                case "gia-tang":
                    sapXepHang = hangKemTon.OrderBy(row => row.SanPham.DonGia).ThenBy(row => row.SanPham.MaSanPham);
                    break;
                case "gia-giam":
                    sapXepHang = hangKemTon.OrderByDescending(row => row.SanPham.DonGia).ThenBy(row => row.SanPham.MaSanPham);
                    break;
                case "ton-tang":
                    sapXepHang = hangKemTon.OrderBy(row => row.TongTon).ThenBy(row => row.SanPham.MaSanPham);
                    break;
                case "ton-giam":
                    sapXepHang = hangKemTon.OrderByDescending(row => row.TongTon).ThenBy(row => row.SanPham.MaSanPham);
                    break;
                default:
                    sapXep = "ma-tang";
                    break;
            }

            if (xuatCsv)
            {
                var loi = KiemTraQuyen(QuyenTaiKhoan.Admin);
                if (loi != null) return loi;
                return TepCsv.Tao("san-pham.csv",
                    new[] { "Mã", "Tên sản phẩm", "Danh mục", "Thương hiệu", "Đơn vị", "Đơn giá", "Tồn kho", "Trạng thái" },
                    sapXepHang.ToList().Select(row => new object[] { row.SanPham.MaSanPham, row.SanPham.TenSanPham,
                        row.Loai.TenLoai, row.SanPham.ThuongHieu, row.SanPham.DonViTinh, row.SanPham.DonGia,
                        row.TongTon, row.SanPham.TrangThai ? "Đang bán" : "Ngừng bán" }));
            }

            var tongSo = hang.Count();
            var tongTrang = Math.Max(1, (tongSo + SoSanPhamMoiTrang - 1) / SoSanPhamMoiTrang);
            trang = Math.Max(1, Math.Min(trang, tongTrang));

            var trangHienTai = sapXepHang
                .Skip((trang - 1) * SoSanPhamMoiTrang)
                .Take(SoSanPhamMoiTrang)
                .ToList();

            var maTrongTrang = trangHienTai.Select(row => row.SanPham.MaSanPham).ToArray();
            var bienTheCuaTrang = maTrongTrang.Length == 0
                ? new Dictionary<int, BienTheSanPham>()
                : Db.BienTheSanPham.AsNoTracking()
                    .Include(bt => bt.SanPhamGoc)
                    .Where(bt => maTrongTrang.Contains(bt.MaSanPham))
                    .ToDictionary(bt => bt.MaSanPham);

            var ketQua = trangHienTai.Select(row =>
            {
                var sp = row.SanPham;
                sp.Loai = row.Loai;
                bienTheCuaTrang.TryGetValue(sp.MaSanPham, out var bt);
                return new SanPhamQuanTri
                {
                    SanPham = sp,
                    MaGoc = bt?.MaSanPhamGoc,
                    TenSanPhamGoc = bt?.SanPhamGoc?.TenSanPham,
                    TenTuyChon = bt?.TenTuyChon,
                    CoBienThe = row.SoBienThe > 0,
                    SoBienThe = row.SoBienThe,
                    TongTonBienThe = row.TongTon
                };
            }).ToList();

            return View(new DanhSachSanPhamQuanTri
            {
                SanPham = ketQua,
                TuKhoa = tuKhoa,
                MaLoai = maLoai,
                TrangThai = trangThai,
                SapXep = sapXep,
                Trang = trang,
                TongTrang = tongTrang,
                TongSo = tongSo,
                KichThuocTrang = SoSanPhamMoiTrang
            });
        }

        [HttpGet]
        public ActionResult Sua(int? id, int? maGoc, int? saoChepTu)
        {
            var sp = id.HasValue ? Db.SanPham.Find(id.Value) : new SanPham { TrangThai = true };
            if (sp == null)
                return HttpNotFound();
            var bt = id.HasValue ? Db.BienTheSanPham.Find(id.Value) : null;
            var maCha = id.HasValue ? bt?.MaSanPhamGoc : maGoc;
            var goc = maCha.HasValue ? Db.SanPham.Find(maCha.Value) : null;
            if (maCha.HasValue && goc == null)
                return HttpNotFound();
            var saoChep = !id.HasValue && !maGoc.HasValue && saoChepTu.HasValue;
            if (saoChep)
            {
                sp = Db.SanPham.AsNoTracking().SingleOrDefault(row => row.MaSanPham == saoChepTu.Value
                    && !Db.BienTheSanPham.Any(btCon => btCon.MaSanPham == row.MaSanPham));
                if (sp == null)
                    return HttpNotFound();
            }
            var tuyChon = id.HasValue && bt == null
                ? (from lienKet in Db.BienTheSanPham.AsNoTracking()
                   join con in Db.SanPham.AsNoTracking() on lienKet.MaSanPham equals con.MaSanPham
                   where lienKet.MaSanPhamGoc == id.Value
                   orderby con.MaSanPham
                   select new TuyChonSanPhamNhap
                   {
                       MaSanPham = con.MaSanPham, TenTuyChon = lienKet.TenTuyChon, DonGia = con.DonGia,
                       SoLuongTon = con.SoLuongTon, TonKhiMo = con.SoLuongTon, TrangThai = con.TrangThai
                   }).ToList()
                : new List<TuyChonSanPhamNhap>();
            GanThongTin(id, goc, tuyChon.Count > 0);
            return View(new SanPhamNhap
            {
                TenSanPham = sp.TenSanPham, DonGia = sp.DonGia, SoLuongTon = saoChep ? 0 : sp.SoLuongTon, TonKhiMo = saoChep ? 0 : sp.SoLuongTon,
                ThuongHieu = goc != null ? goc.ThuongHieu : sp.ThuongHieu, DonViTinh = goc?.DonViTinh ?? sp.DonViTinh,
                HinhAnh = sp.HinhAnh, MoTa = sp.MoTa, MaLoai = goc?.MaLoai ?? sp.MaLoai,
                TrangThai = sp.TrangThai, MaGoc = goc?.MaSanPham, TenTuyChon = bt?.TenTuyChon, TuyChon = tuyChon,
                AnhBoSung = id.HasValue ? string.Join(Environment.NewLine,
                    Db.HinhAnhSanPham.Where(ha => ha.MaSanPham == id.Value).OrderBy(ha => ha.ThuTu)
                        .ThenBy(ha => ha.MaHinhAnh).Select(ha => ha.DuongDan).ToList()) : null
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Sua(int? id, SanPhamNhap model, HttpPostedFileBase anhTaiLen)
        {
            if (model.DonGia.HasValue && !GiaHopLe(model.DonGia))
                ModelState.AddModelError(nameof(model.DonGia), "Đơn giá phải hợp lệ và có tối đa 2 chữ số thập phân.");

            string tepMoi = null;
            bool daLuu = false;
            var tuyChonNgungBan = new List<string>();
            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var sp = id.HasValue ? Db.SanPham.Find(id.Value) : new SanPham();
                    if (sp == null)
                        return HttpNotFound();
                    var bt = id.HasValue ? Db.BienTheSanPham.Find(id.Value) : null;
                    var maGoc = id.HasValue ? bt?.MaSanPhamGoc : model.MaGoc;
                    var goc = maGoc.HasValue ? Db.SanPham.Find(maGoc.Value) : null;
                    var lienKetCu = id.HasValue && !maGoc.HasValue
                        ? Db.BienTheSanPham.Where(row => row.MaSanPhamGoc == id.Value).ToDictionary(row => row.MaSanPham)
                        : new Dictionary<int, BienTheSanPham>();
                    var sanPhamCon = lienKetCu.Count > 0
                        ? Db.SanPham.Where(row => Db.BienTheSanPham.Any(b => b.MaSanPham == row.MaSanPham
                            && b.MaSanPhamGoc == id.Value)).ToDictionary(row => row.MaSanPham)
                        : new Dictionary<int, SanPham>();
                    bool coBienThe = lienKetCu.Count > 0;
                    GanThongTin(id, goc, coBienThe);
                    ModelState.Remove(nameof(model.MaGoc));
                    model.MaGoc = maGoc;
                    if (goc != null)
                    {
                        ModelState.Remove(nameof(model.MaLoai));
                        model.MaLoai = goc.MaLoai;
                        ModelState.Remove(nameof(model.ThuongHieu));
                        ModelState.Remove(nameof(model.DonViTinh));
                        model.ThuongHieu = goc.ThuongHieu;
                        model.DonViTinh = goc.DonViTinh;
                    }
                    else
                    {
                        var thNhap = (model.ThuongHieu ?? "").Trim();
                        if (string.IsNullOrWhiteSpace(thNhap))
                            ModelState.AddModelError(nameof(model.ThuongHieu), "Vui lòng nhập thương hiệu sản phẩm.");
                        else if (thNhap.IndexOf("Góc Văn Phòng", StringComparison.OrdinalIgnoreCase) >= 0)
                            ModelState.AddModelError(nameof(model.ThuongHieu), "Không dùng tên cửa hàng làm thương hiệu. Hãy nhập đúng tên hãng sản phẩm (ví dụ: Excel, Thiên Long, Deli, Hồng Hà...).");
                    }
                    if (!Db.LoaiSanPham.Any(row => row.MaLoai == model.MaLoai))
                        ModelState.AddModelError(nameof(model.MaLoai), "Chọn một danh mục có sẵn.");
                    var chuyenTon = 0;
                    model.TuyChon = model.TuyChon ?? new List<TuyChonSanPhamNhap>();
                    if (maGoc.HasValue)
                        KiemTraBienThe(model, goc, id);
                    else
                        chuyenTon = KiemTraTuyChon(model, sp, lienKetCu, sanPhamCon);
                    var theoTuyChon = coBienThe || (!maGoc.HasValue && model.TuyChon.Any(row => !row.Xoa));
                    if (theoTuyChon)
                        ModelState.Remove(nameof(model.SoLuongTon));
                    if (!theoTuyChon && id.HasValue && model.SoLuongTon != model.TonKhiMo && model.TonKhiMo != sp.SoLuongTon)
                    {
                        ModelState.AddModelError(nameof(model.SoLuongTon), "Tồn kho đã thay đổi. Mở lại trang để lấy số lượng mới.");
                    }

                    var anhBoSung = (model.AnhBoSung ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(anh => anh.Trim()).Where(anh => anh.Length > 0).Distinct().ToArray();
                    if (!string.IsNullOrWhiteSpace(model.HinhAnh) && !DuongDanAnhHopLe(model.HinhAnh.Trim()))
                        ModelState.AddModelError(nameof(model.HinhAnh), "Dùng đường dẫn ~/Content/... hoặc một URL HTTPS.");
                    if (anhBoSung.Length > 10 || anhBoSung.Any(anh => !DuongDanAnhHopLe(anh)))
                        ModelState.AddModelError(nameof(model.AnhBoSung), "Tối đa 10 ảnh hợp lệ, mỗi dòng một đường dẫn.");

                    if (!ModelState.IsValid)
                        return View(model);

                    if (anhTaiLen != null && anhTaiLen.ContentLength > 0)
                    {
                        try { model.HinhAnh = LuuAnhTaiLen(anhTaiLen, out tepMoi); }
                        catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException)
                        {
                            ModelState.AddModelError("anhTaiLen", "Chọn JPEG hoặc PNG đúng định dạng, tối đa 2 MB và 16 triệu điểm ảnh.");
                            return View(model);
                        }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Runtime.InteropServices.ExternalException)
                        {
                            ModelState.AddModelError("anhTaiLen", "Máy chủ chưa lưu được ảnh sản phẩm.");
                            return View(model);
                        }
                    }

                    var tonTruoc = sp.SoLuongTon;
                    sp.TenSanPham = model.TenSanPham.Trim();
                    sp.DonGia = model.DonGia.Value;
                    if (theoTuyChon)
                        sp.SoLuongTon = 0;
                    else if (!id.HasValue || model.SoLuongTon != model.TonKhiMo)
                        sp.SoLuongTon = model.SoLuongTon.Value;
                    sp.HinhAnh = model.HinhAnh?.Trim();
                    sp.MoTa = model.MoTa?.Trim();
                    sp.ThuongHieu = string.IsNullOrWhiteSpace(model.ThuongHieu) ? null : model.ThuongHieu.Trim();
                    sp.DonViTinh = model.DonViTinh.Trim();
                    sp.MaLoai = model.MaLoai;
                    sp.TrangThai = model.TrangThai;
                    foreach (var con in sanPhamCon.Values)
                        con.ThuongHieu = sp.ThuongHieu;
                    if (!id.HasValue)
                        Db.SanPham.Add(sp);
                    if (bt != null)
                        bt.TenTuyChon = model.TenTuyChon.Trim();
                    Db.SaveChanges();
                    if (goc != null && !id.HasValue)
                        Db.BienTheSanPham.Add(new BienTheSanPham
                        {
                            MaSanPham = sp.MaSanPham, MaSanPhamGoc = goc.MaSanPham, TenTuyChon = model.TenTuyChon.Trim()
                        });
                    LuuAnhBoSung(sp.MaSanPham, anhBoSung);
                    var thoiDiem = DateTime.Now;
                    QuanLyKho.Ghi(Db, sp, sp.SoLuongTon - tonTruoc, id.HasValue ? "DieuChinh" : "Nhap",
                        TaiKhoanHienTai.MaTaiKhoan, thoiDiem,
                        ghiChu: chuyenTon > 0 ? "Chuyển tồn sang tùy chọn đầu tiên" : "Lưu sản phẩm");
                    if (theoTuyChon)
                        LuuTuyChon(model.TuyChon, sp, lienKetCu, sanPhamCon, chuyenTon, thoiDiem, tuyChonNgungBan);
                    Db.SaveChanges();
                    giaoDich.Commit();
                    daLuu = true;
                }

                TempData["ThongBao"] = tuyChonNgungBan.Count == 0 ? "Đã lưu sản phẩm."
                    : "Đã lưu sản phẩm. Đã ngừng bán tùy chọn còn tồn hoặc có dữ liệu liên quan: "
                        + string.Join(", ", tuyChonNgungBan) + ".";
                return RedirectToAction("Index");
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql
                && (sql.Number == 2601 || sql.Number == 2627 || sql.Number == 547))
            {
                ModelState.AddModelError("", "Tên tùy chọn bị trùng hoặc dữ liệu liên quan đã thay đổi.");
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                ModelState.AddModelError("", "Sản phẩm đang được cập nhật. Kiểm tra lại trước khi lưu.");
            }
            finally
            {
                if (!daLuu && tepMoi != null)
                {
                    try { System.IO.File.Delete(tepMoi); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult HangLoat(int[] maChon, string thaoTac, int? loaiMoi,
            string tuKhoa, int? maLoai, string trangThai, string sapXep, int? trang)
        {
            if (!ModelState.IsValid || maChon == null || maChon.Length == 0 || maChon.Length > 200
                || maChon.Any(ma => ma <= 0) || (thaoTac != "bat" && thaoTac != "ngung" && thaoTac != "chuyen"))
            {
                TempData["Loi"] = "Chọn từ 1 đến 200 sản phẩm và một thao tác hợp lệ.";
                return RedirectToAction("Index", new { tuKhoa, maLoai, trangThai, sapXep, trang });
            }

            var ids = maChon.Distinct().ToArray();
            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var maAdmin = TaiKhoanHienTai.MaTaiKhoan;
                    if (!Db.TaiKhoan.Any(tk => tk.MaTaiKhoan == maAdmin && tk.VaiTro && tk.TrangThai))
                        return new HttpStatusCodeResult(403);
                    if (thaoTac == "chuyen")
                    {
                        if (!loaiMoi.HasValue || !Db.LoaiSanPham.Any(loai => loai.MaLoai == loaiMoi && loai.MaLoaiCha != null))
                        {
                            TempData["Loi"] = "Hãy chọn danh mục con.";
                            return RedirectToAction("Index", new { tuKhoa, maLoai, trangThai, sapXep, trang });
                        }
                        var goc = Db.BienTheSanPham.Where(bt => ids.Contains(bt.MaSanPham))
                            .Select(bt => bt.MaSanPhamGoc).ToList().Concat(ids).Distinct().ToArray();
                        var hang = Db.SanPham.Where(sp => sp.MaLoai != loaiMoi &&
                            (goc.Contains(sp.MaSanPham) || Db.BienTheSanPham.Any(bt =>
                                bt.MaSanPham == sp.MaSanPham && goc.Contains(bt.MaSanPhamGoc)))).ToList();
                        foreach (var sp in hang) sp.MaLoai = loaiMoi.Value;
                    }
                    else
                    {
                        var dangBan = thaoTac == "bat";
                        var hang = Db.SanPham.Where(sp => ids.Contains(sp.MaSanPham) && sp.TrangThai != dangBan).ToList();
                        foreach (var sp in hang) sp.TrangThai = dangBan;
                    }

                    var soDong = Db.SaveChanges();
                    giaoDich.Commit();
                    TempData["ThongBao"] = $"Đã cập nhật {soDong} dòng sản phẩm.";
                }
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Sản phẩm đang được cập nhật. Hãy thử lại.";
            }
            return RedirectToAction("Index", new { tuKhoa, maLoai, trangThai, sapXep, trang });
        }

        private string LuuAnhTaiLen(HttpPostedFileBase tep, out string tepMoi)
        {
            tepMoi = null;
            var duoi = Path.GetExtension(tep.FileName)?.ToLowerInvariant();
            var mime = tep.ContentType?.ToLowerInvariant();
            var jpeg = (duoi == ".jpg" || duoi == ".jpeg") && mime == "image/jpeg";
            if (tep.ContentLength > 2 * 1024 * 1024 || (!jpeg && (duoi != ".png" || mime != "image/png")))
                throw new ArgumentException("Ảnh không hợp lệ.");

            var format = jpeg ? ImageFormat.Jpeg : ImageFormat.Png;
            using (var anh = Image.FromStream(tep.InputStream, false, true))
            {
                if (anh.RawFormat.Guid != format.Guid || (long)anh.Width * anh.Height > 16000000)
                    throw new ArgumentException("Ảnh không hợp lệ.");
                var ten = Guid.NewGuid().ToString("N") + (jpeg ? ".jpg" : ".png");
                var thuMuc = Server.MapPath("~/Content/Images/SanPham");
                Directory.CreateDirectory(thuMuc);
                var duongDan = Path.Combine(thuMuc, ten);
                using (var stream = new FileStream(duongDan, FileMode.CreateNew, FileAccess.Write))
                {
                    tepMoi = duongDan;
                    using (var bitmap = new Bitmap(anh))
                        bitmap.Save(stream, format);
                }
                return "~/Content/Images/SanPham/" + ten;
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Xoa(int id, string tuKhoa, int? maLoai, string trangThai, string sapXep, int? trang)
        {
            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var sp = Db.SanPham.Find(id);
                    if (sp == null)
                        return HttpNotFound();
                    var bt = Db.BienTheSanPham.Find(id);
                    if ((bt != null && sp.SoLuongTon > 0) || CoDuLieuCanGiu(id)
                        || Db.BienTheSanPham.Any(row => row.MaSanPhamGoc == id))
                    {
                        sp.TrangThai = false;
                        TempData["ThongBao"] = "Đã ngừng bán sản phẩm để giữ dữ liệu liên quan.";
                    }
                    else
                    {
                        XoaSanPham(sp, bt);
                        TempData["ThongBao"] = "Đã xóa sản phẩm.";
                    }
                    Db.SaveChanges();
                    giaoDich.Commit();
                }
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex)
                || (ex is DbUpdateException && ex.GetBaseException() is SqlException sql && sql.Number == 547))
            {
                TempData.Remove("ThongBao");
                TempData["Loi"] = "Dữ liệu sản phẩm vừa thay đổi. Hãy kiểm tra lại.";
            }
            return RedirectToAction("Index", new { tuKhoa, maLoai, trangThai, sapXep, trang });
        }

        private void KiemTraBienThe(SanPhamNhap model, SanPham goc, int? id)
        {
            if (string.IsNullOrWhiteSpace(model.TenTuyChon))
                ModelState.AddModelError(nameof(model.TenTuyChon), "Nhập tên tùy chọn.");
            if (goc == null || Db.BienTheSanPham.Any(bt => bt.MaSanPham == goc.MaSanPham))
            {
                ModelState.AddModelError("", "Sản phẩm gốc không hợp lệ.");
                return;
            }
            var tuyChon = Db.BienTheSanPham.Where(bt => bt.MaSanPhamGoc == goc.MaSanPham);
            var maHienTai = id.GetValueOrDefault();
            if (tuyChon.Where(bt => bt.MaSanPham != maHienTai).Select(bt => bt.TenTuyChon)
                .ToList().Any(ten => string.Equals(ten, model.TenTuyChon?.Trim(), StringComparison.OrdinalIgnoreCase)))
                ModelState.AddModelError(nameof(model.TenTuyChon), "Tên tùy chọn đã có trong sản phẩm.");
            if (!id.HasValue && !tuyChon.Any()
                && (goc.SoLuongTon != 0 || Db.ChiTietDonHang.Any(row => row.MaSanPham == goc.MaSanPham)))
                ModelState.AddModelError("", "Chỉ có thể tạo biến thể đầu tiên khi sản phẩm gốc chưa có đơn và tồn kho bằng 0.");
        }

        private static bool GiaHopLe(decimal? gia)
        {
            return gia.HasValue && gia.Value >= 0m && gia.Value <= 9999999999999999.99m
                && gia.Value == Math.Round(gia.Value, 2);
        }

        private int KiemTraTuyChon(SanPhamNhap model, SanPham goc, Dictionary<int, BienTheSanPham> lienKetCu,
            Dictionary<int, SanPham> sanPhamCon)
        {
            var maCuDaGui = model.TuyChon.Where(row => row.MaSanPham.HasValue).Select(row => row.MaSanPham.Value).ToArray();
            if (maCuDaGui.Length != lienKetCu.Count || maCuDaGui.Distinct().Count() != lienKetCu.Count
                || maCuDaGui.Any(ma => !lienKetCu.ContainsKey(ma)))
            {
                ModelState.AddModelError("", "Danh sách tùy chọn đã thay đổi. Hãy mở lại trang để cập nhật.");
                return 0;
            }

            var tenDaDung = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var conLai = model.TuyChon.Where(row => !row.Xoa).ToList();
            for (var i = 0; i < model.TuyChon.Count; i++)
            {
                var row = model.TuyChon[i];
                var tienTo = "TuyChon[" + i + "].";
                var coSan = row.MaSanPham.HasValue;
                if (row.Xoa)
                {
                    if (coSan && (sanPhamCon[row.MaSanPham.Value].SoLuongTon > 0 || CoDuLieuCanGiu(row.MaSanPham.Value)))
                        tenDaDung.Add(lienKetCu[row.MaSanPham.Value].TenTuyChon);
                    continue;
                }

                row.TenTuyChon = row.TenTuyChon?.Trim();
                if (string.IsNullOrWhiteSpace(row.TenTuyChon) || row.TenTuyChon.Length > 100)
                    ModelState.AddModelError(tienTo + nameof(row.TenTuyChon), "Nhập tên tùy chọn từ 1 đến 100 ký tự.");
                if (!GiaHopLe(row.DonGia))
                    ModelState.AddModelError(tienTo + nameof(row.DonGia), "Nhập giá hợp lệ, tối đa 2 chữ số thập phân.");
                if (!row.SoLuongTon.HasValue || row.SoLuongTon < 0)
                    ModelState.AddModelError(tienTo + nameof(row.SoLuongTon), "Nhập số lượng tồn từ 0 trở lên.");
                else if (coSan && (!row.TonKhiMo.HasValue
                    || (row.SoLuongTon != row.TonKhiMo && row.TonKhiMo != sanPhamCon[row.MaSanPham.Value].SoLuongTon)))
                    ModelState.AddModelError(tienTo + nameof(row.SoLuongTon), "Tồn kho đã thay đổi. Hãy mở lại trang.");
            }
            for (var i = 0; i < model.TuyChon.Count; i++)
            {
                var row = model.TuyChon[i];
                if (!row.Xoa && !string.IsNullOrEmpty(row.TenTuyChon) && !tenDaDung.Add(row.TenTuyChon))
                    ModelState.AddModelError("TuyChon[" + i + "].TenTuyChon", "Tên tùy chọn đã có trong sản phẩm.");
            }

            if (lienKetCu.Count > 0)
            {
                if (goc.SoLuongTon != 0)
                    ModelState.AddModelError("", "Sản phẩm gốc còn tồn kho. Kiểm tra tồn trước khi lưu nhóm tùy chọn.");
                return 0;
            }
            if (conLai.Count == 0)
                return 0;

            if (goc.MaSanPham != 0 && Db.ChiTietDonHang.Any(row => row.MaSanPham == goc.MaSanPham
                && row.DonHang.DaTruTon && row.DonHang.TrangThai != TrangThaiDonHang.HoanThanh
                && row.DonHang.TrangThai != TrangThaiDonHang.DaHuy))
                ModelState.AddModelError("", "Sản phẩm còn đơn có thể hoàn tồn. Hãy xử lý các đơn đó trước khi thêm tùy chọn.");
            if (goc.MaSanPham != 0 && model.TonKhiMo != goc.SoLuongTon)
                ModelState.AddModelError("", "Tồn kho của sản phẩm gốc đã thay đổi. Hãy mở lại trang.");
            if (goc.SoLuongTon <= 0)
                return 0;
            if (!model.ChuyenTon)
                ModelState.AddModelError("", "Hãy chọn chuyển tồn hiện tại sang tùy chọn đầu tiên trước khi lưu.");
            if ((long?)conLai[0].SoLuongTon + goc.SoLuongTon > int.MaxValue)
                ModelState.AddModelError("", "Số lượng tồn của tùy chọn đầu tiên vượt giới hạn sau khi chuyển.");
            return goc.SoLuongTon;
        }

        private void LuuTuyChon(List<TuyChonSanPhamNhap> tuyChon, SanPham goc,
            Dictionary<int, BienTheSanPham> lienKetCu, Dictionary<int, SanPham> sanPhamCon,
            int chuyenTon, DateTime thoiDiem, List<string> ngungBan)
        {
            var tenCu = lienKetCu.ToDictionary(row => row.Key, row => row.Value.TenTuyChon);
            var canDoiTen = new List<BienTheSanPham>();
            foreach (var row in tuyChon.Where(row => row.MaSanPham.HasValue))
            {
                var ma = row.MaSanPham.Value;
                var lienKet = lienKetCu[ma];
                var con = sanPhamCon[ma];
                if (row.Xoa)
                {
                    if (con.SoLuongTon > 0 || CoDuLieuCanGiu(ma))
                    {
                        con.TrangThai = false;
                        ngungBan.Add(lienKet.TenTuyChon);
                        DongBoTuyChon(con, goc);
                    }
                    else
                        XoaSanPham(con, lienKet);
                }
                else if (!string.Equals(row.TenTuyChon, lienKet.TenTuyChon, StringComparison.Ordinal))
                    canDoiTen.Add(lienKet);
            }
            // Giải phóng các tên cũ trước để hai tùy chọn có thể đổi tên cho nhau trong một lần lưu.
            foreach (var lienKet in canDoiTen)
                lienKet.TenTuyChon = Guid.NewGuid().ToString("N");
            Db.SaveChanges();

            var maNguoiSua = TaiKhoanHienTai.MaTaiKhoan;
            foreach (var row in tuyChon.Where(row => !row.Xoa))
            {
                if (row.MaSanPham.HasValue)
                {
                    var ma = row.MaSanPham.Value;
                    var con = sanPhamCon[ma];
                    var tonTruoc = con.SoLuongTon;
                    if (row.SoLuongTon != row.TonKhiMo)
                        con.SoLuongTon = row.SoLuongTon.Value;
                    if (!string.Equals(row.TenTuyChon, tenCu[ma], StringComparison.Ordinal))
                        con.TenSanPham = TenSanPhamTuyChon(goc, row.TenTuyChon);
                    lienKetCu[ma].TenTuyChon = row.TenTuyChon;
                    con.DonGia = row.DonGia.Value;
                    con.TrangThai = row.TrangThai;
                    DongBoTuyChon(con, goc);
                    QuanLyKho.Ghi(Db, con, con.SoLuongTon - tonTruoc, "DieuChinh", maNguoiSua, thoiDiem,
                        ghiChu: "Điều chỉnh tồn tùy chọn");
                }
                else
                {
                    var con = new SanPham
                    {
                        TenSanPham = TenSanPhamTuyChon(goc, row.TenTuyChon), DonGia = row.DonGia.Value,
                        SoLuongTon = row.SoLuongTon.Value, TrangThai = row.TrangThai, MoTa = goc.MoTa
                    };
                    DongBoTuyChon(con, goc);
                    Db.SanPham.Add(con);
                    Db.SaveChanges();
                    Db.BienTheSanPham.Add(new BienTheSanPham
                    {
                        MaSanPham = con.MaSanPham, MaSanPhamGoc = goc.MaSanPham, TenTuyChon = row.TenTuyChon
                    });
                    QuanLyKho.Ghi(Db, con, con.SoLuongTon, "Nhap", maNguoiSua, thoiDiem, ghiChu: "Tồn đầu tùy chọn");
                    if (chuyenTon > 0)
                    {
                        con.SoLuongTon += chuyenTon;
                        QuanLyKho.Ghi(Db, con, chuyenTon, "DieuChinh", maNguoiSua, thoiDiem, ghiChu: "Nhận tồn từ sản phẩm gốc");
                        chuyenTon = 0;
                    }
                }
            }
        }

        private static string TenSanPhamTuyChon(SanPham goc, string tenTuyChon)
        {
            var doDaiToiDa = 200 - " - ".Length - tenTuyChon.Length;
            return goc.TenSanPham.Substring(0, Math.Min(goc.TenSanPham.Length, doDaiToiDa)).TrimEnd() + " - " + tenTuyChon;
        }

        private static void DongBoTuyChon(SanPham con, SanPham goc)
        {
            con.MaLoai = goc.MaLoai;
            con.ThuongHieu = goc.ThuongHieu;
            con.DonViTinh = goc.DonViTinh;
        }

        private bool CoDuLieuCanGiu(int id)
        {
            return Db.ChiTietDonHang.Any(row => row.MaSanPham == id)
                || Db.LichSuKho.Any(row => row.MaSanPham == id) || Db.DanhGia.Any(row => row.MaSanPham == id);
        }

        private void XoaSanPham(SanPham sp, BienTheSanPham lienKet)
        {
            var ma = sp.MaSanPham;
            if (lienKet != null)
                Db.BienTheSanPham.Remove(lienKet);
            Db.HinhAnhSanPham.RemoveRange(Db.HinhAnhSanPham.Where(row => row.MaSanPham == ma));
            Db.SanPhamKhuyenMai.RemoveRange(Db.SanPhamKhuyenMai.Where(row => row.MaSanPham == ma));
            Db.YeuThich.RemoveRange(Db.YeuThich.Where(row => row.MaSanPham == ma));
            Db.SaveChanges();
            Db.SanPham.Remove(sp);
        }

        private void LuuAnhBoSung(int ma, string[] duongDan)
        {
            var cu = Db.HinhAnhSanPham.Where(ha => ha.MaSanPham == ma).OrderBy(ha => ha.MaHinhAnh).ToList();
            for (var i = 0; i < duongDan.Length; i++)
            {
                var anh = cu.FirstOrDefault(ha => ha.DuongDan == duongDan[i]);
                if (anh == null)
                    Db.HinhAnhSanPham.Add(new HinhAnhSanPham { MaSanPham = ma, DuongDan = duongDan[i], ThuTu = i });
                else
                {
                    anh.ThuTu = i;
                    cu.Remove(anh);
                }
            }
            Db.HinhAnhSanPham.RemoveRange(cu);
        }

        private static bool DuongDanAnhHopLe(string anh)
        {
            if (anh.Length > 255 || anh.Contains("\\") || anh.Any(char.IsControl))
                return false;
            if (anh.StartsWith("~/Content/", StringComparison.OrdinalIgnoreCase))
                return !anh.Contains("..") && !anh.Contains("%") && !anh.Contains("?") && !anh.Contains("#") && !anh.Contains(":");
            return Uri.TryCreate(anh, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
                && string.IsNullOrEmpty(uri.UserInfo);
        }

        private void GanThongTin(int? id, SanPham goc, bool coBienThe)
        {
            ViewBag.MaSanPham = id;
            ViewBag.TenGoc = goc?.TenSanPham;
            ViewBag.CoBienThe = coBienThe;
            if (goc == null)
                ViewBag.ThuongHieu = Db.SanPham.Where(sp => sp.ThuongHieu != null && sp.ThuongHieu != "")
                    .Select(sp => sp.ThuongHieu).Distinct().OrderBy(ten => ten).ToList();
        }
    }
}
