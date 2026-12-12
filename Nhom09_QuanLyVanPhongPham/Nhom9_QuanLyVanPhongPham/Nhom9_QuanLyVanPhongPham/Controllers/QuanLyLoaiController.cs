using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class QuanLyLoaiController : AdminController
    {
        [HttpGet]
        public ActionResult Index()
        {
            var tatCaLoai = Db.LoaiSanPham.AsNoTracking()
                .OrderBy(loai => loai.ThuTu)
                .ThenBy(loai => loai.MaLoai)
                .ToList();

            var soSanPhamTheoLoai = Db.SanPham.AsNoTracking()
                .Where(sp => !Db.BienTheSanPham.Any(bt => bt.MaSanPham == sp.MaSanPham))
                .GroupBy(sp => sp.MaLoai)
                .Select(nhom => new { MaLoai = nhom.Key, SoSanPham = nhom.Count() })
                .ToDictionary(x => x.MaLoai, x => x.SoSanPham);

            var goc = tatCaLoai.Where(loai => !loai.MaLoaiCha.HasValue).ToList();
            var danhSachNhom = new List<NhomDanhMucQuanTri>();
            foreach (var loaiGoc in goc)
            {
                var con = tatCaLoai
                    .Where(item => item.MaLoaiCha == loaiGoc.MaLoai)
                    .Select(item => new MucDanhMucQuanTri
                    {
                        Loai = item,
                        SoSanPham = soSanPhamTheoLoai.ContainsKey(item.MaLoai) ? soSanPhamTheoLoai[item.MaLoai] : 0
                    })
                    .ToList();

                var soTrucTiep = soSanPhamTheoLoai.ContainsKey(loaiGoc.MaLoai) ? soSanPhamTheoLoai[loaiGoc.MaLoai] : 0;
                danhSachNhom.Add(new NhomDanhMucQuanTri
                {
                    Loai = loaiGoc,
                    SoSanPham = soTrucTiep + con.Sum(x => x.SoSanPham),
                    DanhMucCon = con
                });
            }

            ViewBag.CauHinhDanhMuc = CauHinhDanhMucService.LayTatCa();
            return View(danhSachNhom);
        }

        [HttpGet]
        public ActionResult Sua(int? id)
        {
            var loai = id.HasValue ? Db.LoaiSanPham.Find(id.Value) : new LoaiSanPham();
            if (loai == null)
                return HttpNotFound();

            var cauHinh = id.HasValue ? CauHinhDanhMucService.LayTheoMa(id.Value) : new CauHinhDanhMucItem();
            GanThongTinSua(id, loai, cauHinh.Icon, !cauHinh.DaAn);
            return View(new LoaiSanPhamNhap
            {
                TenLoai = loai.TenLoai,
                MoTa = loai.MoTa,
                ThuTu = loai.ThuTu
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Sua(int? id, LoaiSanPhamNhap model, string icon, bool? dangHienThi)
        {
            var loaiTam = id.HasValue ? Db.LoaiSanPham.AsNoTracking().SingleOrDefault(x => x.MaLoai == id.Value) : new LoaiSanPham();
            if (loaiTam == null)
                return HttpNotFound();

            var hienThi = dangHienThi ?? false;
            GanThongTinSua(id, loaiTam, icon, hienThi);
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                int maLoaiDaLuu;
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var loai = id.HasValue ? Db.LoaiSanPham.Find(id.Value) : new LoaiSanPham();
                    if (loai == null)
                        return HttpNotFound();

                    loai.TenLoai = model.TenLoai.Trim();
                    loai.MoTa = model.MoTa?.Trim();
                    if (!id.HasValue)
                    {
                        loai.MaLoaiCha = null;
                        var maxThuTu = Db.LoaiSanPham.Where(x => x.MaLoaiCha == null).Select(x => (int?)x.ThuTu).Max() ?? 0;
                        loai.ThuTu = maxThuTu + 1;
                        Db.LoaiSanPham.Add(loai);
                    }

                    Db.SaveChanges();
                    maLoaiDaLuu = loai.MaLoai;
                    giaoDich.Commit();
                }

                CauHinhDanhMucService.Luu(maLoaiDaLuu, icon, !hienThi);
                TempData["ThongBao"] = id.HasValue ? "Đã cập nhật danh mục." : "Đã thêm danh mục mới.";
                return RedirectToAction("Index");
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql && (sql.Number == 2601 || sql.Number == 2627 || sql.Number == 547))
            {
                ModelState.AddModelError("", "Tên danh mục này đã tồn tại. Vui lòng nhập tên khác.");
            }
            catch (System.Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                ModelState.AddModelError("", "Danh mục đang được cập nhật. Vui lòng thử lại.");
            }

            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ChuyenSanPham(int maLoaiNguon, int? maLoaiDich, int[] maSanPhamChon)
        {
            if (maSanPhamChon == null || maSanPhamChon.Length == 0)
            {
                TempData["Loi"] = "Hãy tích chọn ít nhất một sản phẩm cần chuyển.";
                return RedirectToAction("Sua", new { id = maLoaiNguon });
            }
            if (!maLoaiDich.HasValue || maLoaiDich.Value == maLoaiNguon)
            {
                TempData["Loi"] = "Vui lòng chọn một danh mục đích khác.";
                return RedirectToAction("Sua", new { id = maLoaiNguon });
            }

            try
            {
                string tenDich;
                int soSanPhamDaChuyen;
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var loaiDich = Db.LoaiSanPham.Find(maLoaiDich.Value);
                    if (loaiDich == null)
                    {
                        TempData["Loi"] = "Danh mục đích không tồn tại.";
                        return RedirectToAction("Sua", new { id = maLoaiNguon });
                    }

                    var maChon = maSanPhamChon.Distinct().ToList();
                    var maBienThe = Db.BienTheSanPham
                        .Where(bt => maChon.Contains(bt.MaSanPhamGoc))
                        .Select(bt => bt.MaSanPham)
                        .ToList();
                    var tatCaMaCanChuyen = maChon.Concat(maBienThe).Distinct().ToList();

                    var cacSanPham = Db.SanPham.Where(sp => tatCaMaCanChuyen.Contains(sp.MaSanPham)).ToList();
                    foreach (var sp in cacSanPham)
                        sp.MaLoai = loaiDich.MaLoai;

                    Db.SaveChanges();
                    giaoDich.Commit();
                    tenDich = loaiDich.TenLoai;
                    soSanPhamDaChuyen = maChon.Count;
                }

                TempData["ThongBao"] = "Đã chuyển " + soSanPhamDaChuyen + " sản phẩm sang danh mục \"" + tenDich + "\".";
            }
            catch (System.Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Dữ liệu đang được cập nhật. Vui lòng thử lại.";
            }

            return RedirectToAction("Sua", new { id = maLoaiNguon });
        }

        private void GanThongTinSua(int? id, LoaiSanPham loai, string iconHienTai, bool dangHienThi)
        {
            ViewBag.MaLoai = id;
            ViewBag.DanhSachIcon = CauHinhDanhMucService.DanhSachIcon;
            ViewBag.IconHienTai = string.IsNullOrWhiteSpace(iconHienTai)
                ? CauHinhDanhMucService.IconMacDinh(loai.TenLoai)
                : iconHienTai;
            ViewBag.DangHienThi = dangHienThi;

            var tatCaLoai = Db.LoaiSanPham.AsNoTracking()
                .OrderBy(x => x.ThuTu)
                .ThenBy(x => x.MaLoai)
                .ToList();
            var tenTheoMa = tatCaLoai.ToDictionary(x => x.MaLoai, x => x.TenLoai);

            ViewBag.TenNhomCha = loai.MaLoaiCha.HasValue && tenTheoMa.ContainsKey(loai.MaLoaiCha.Value)
                ? tenTheoMa[loai.MaLoaiCha.Value]
                : null;

            if (id.HasValue)
            {
                var maLoaiCon = tatCaLoai.Where(x => x.MaLoaiCha == id.Value).Select(x => x.MaLoai).ToList();
                var maTapThuoc = new HashSet<int>(maLoaiCon) { id.Value };

                var sanPhamThuoc = Db.SanPham.AsNoTracking()
                    .Where(sp => !Db.BienTheSanPham.Any(bt => bt.MaSanPham == sp.MaSanPham) && maTapThuoc.Contains(sp.MaLoai))
                    .OrderBy(sp => sp.MaSanPham)
                    .ToList();
                ViewBag.SanPhamTrongDanhMuc = sanPhamThuoc;

                var danhMucDich = tatCaLoai
                    .Where(x => x.MaLoai != id.Value)
                    .Select(x => new SelectListItem
                    {
                        Value = x.MaLoai.ToString(),
                        Text = x.MaLoaiCha.HasValue && tenTheoMa.ContainsKey(x.MaLoaiCha.Value)
                            ? tenTheoMa[x.MaLoaiCha.Value] + " › " + x.TenLoai
                            : x.TenLoai
                    })
                    .ToList();
                ViewBag.DanhMucDich = danhMucDich;
            }
            else
            {
                ViewBag.SanPhamTrongDanhMuc = new List<SanPham>();
                ViewBag.DanhMucDich = new List<SelectListItem>();
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Xoa(int id)
        {
            var loai = Db.LoaiSanPham.Find(id);
            if (loai == null)
                return HttpNotFound();
            Db.LoaiSanPham.Remove(loai);
            try
            {
                Db.SaveChanges();
                CauHinhDanhMucService.Xoa(id);
                TempData["ThongBao"] = "Đã xóa danh mục.";
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql && sql.Number == 547)
            {
                TempData["Loi"] = "Danh mục còn sản phẩm hoặc mục con. Hãy chuyển các mục liên quan trước khi xóa.";
            }
            return RedirectToAction("Index");
        }
    }
}
