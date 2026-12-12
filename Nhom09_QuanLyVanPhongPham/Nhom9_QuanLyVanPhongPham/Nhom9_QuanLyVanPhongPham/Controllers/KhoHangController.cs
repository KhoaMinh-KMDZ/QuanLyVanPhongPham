using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class KhoHangController : CuaHangController
    {
        private const int SoDongMoiTrang = 25;

        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result == null)
                context.Result = KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien);
        }

        [HttpGet]
        public ActionResult Index(string tuKhoa, int? maLoai, string mucTon, bool sapHet = false, int trang = 1)
        {
            if (string.IsNullOrEmpty(mucTon) && sapHet)
                mucTon = "sap-het";

            var hang = Db.SanPham.AsNoTracking()
                .Where(sp => !Db.BienTheSanPham.Any(bt => bt.MaSanPhamGoc == sp.MaSanPham));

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

            var tongTatCa = hang.Count();
            var soSapHet = hang.Count(sp => sp.TrangThai && sp.SoLuongTon <= QuanLyKho.NguongSapHet);
            var soHetHang = hang.Count(sp => sp.TrangThai && sp.SoLuongTon == 0);

            switch (mucTon)
            {
                case "sap-het":
                    hang = hang.Where(sp => sp.TrangThai && sp.SoLuongTon <= QuanLyKho.NguongSapHet);
                    break;
                case "het-hang":
                    hang = hang.Where(sp => sp.TrangThai && sp.SoLuongTon == 0);
                    break;
                default:
                    mucTon = null;
                    break;
            }

            var tongKetQua = hang.Count();
            var tongTrang = Math.Max(1, (tongKetQua + SoDongMoiTrang - 1) / SoDongMoiTrang);
            trang = Math.Max(1, Math.Min(trang, tongTrang));

            var sapXep = mucTon == "sap-het" || mucTon == "het-hang"
                ? hang.OrderBy(sp => sp.SoLuongTon).ThenBy(sp => sp.TenSanPham).ThenBy(sp => sp.MaSanPham)
                : hang.OrderBy(sp => sp.TenSanPham).ThenBy(sp => sp.MaSanPham);

            var danhSach = sapXep
                .Skip((trang - 1) * SoDongMoiTrang)
                .Take(SoDongMoiTrang)
                .Include(sp => sp.Loai)
                .ToList();

            var laAdmin = TaiKhoanHienTai.Quyen == QuyenTaiKhoan.Admin;
            var nhapKhoService = new YeuCauNhapKhoService();
            ViewBag.LaAdmin = laAdmin;
            ViewBag.SoPhieuChoDuyet = laAdmin
                ? nhapKhoService.DemChoDuyet()
                : nhapKhoService.DemChoDuyet(TaiKhoanHienTai.MaTaiKhoan);

            return View(new DanhSachKhoHangQuanTri
            {
                SanPham = danhSach,
                TuKhoa = tuKhoa,
                MaLoai = maLoai,
                MucTon = mucTon,
                TongTatCa = tongTatCa,
                SoSapHet = soSapHet,
                SoHetHang = soHetHang,
                Trang = trang,
                TongTrang = tongTrang,
                TongKetQua = tongKetQua,
                KichThuocTrang = SoDongMoiTrang
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Nhap(int id, int? soLuong, string ghiChu)
        {
            var laAdmin = TaiKhoanHienTai.Quyen == QuyenTaiKhoan.Admin;
            var ghiChuSach = (ghiChu ?? "").Trim();

            if (!soLuong.HasValue || soLuong <= 0 || ghiChuSach.Length > 255)
            {
                TempData["Loi"] = "Nhập số lượng dương và ghi chú tối đa 255 ký tự.";
                return RedirectToAction("LichSu", new { id });
            }

            // Nhân viên gửi yêu cầu nhập kho lên Quản trị viên duyệt (bắt buộc nhập ghi chú/lý do)
            if (!laAdmin)
            {
                if (ghiChuSach.Length == 0)
                {
                    TempData["Loi"] = "Bắt buộc nhập lý do / ghi chú nhập hàng trước khi gửi yêu cầu.";
                    return RedirectToAction("LichSu", new { id });
                }

                var sp = Db.SanPham.AsNoTracking().SingleOrDefault(row => row.MaSanPham == id);
                if (sp == null || Db.BienTheSanPham.Any(row => row.MaSanPhamGoc == id))
                    return HttpNotFound();

                var chiTiet = new List<ChiTietPhieuNhap>
                {
                    new ChiTietPhieuNhap
                    {
                        MaSanPham = sp.MaSanPham,
                        TenSanPham = sp.TenSanPham,
                        DonViTinh = sp.DonViTinh,
                        TonKhiTao = sp.SoLuongTon,
                        SoLuongNhap = soLuong.Value
                    }
                };
                var phieu = new YeuCauNhapKhoService().TaoPhieu(TaiKhoanHienTai, ghiChuSach, chiTiet);
                TempData["ThongBao"] = "Đã gửi phiếu yêu cầu nhập kho #PN-" + phieu.MaPhieu.ToString("D3") + " chờ Quản trị viên duyệt.";
                return RedirectToAction("DuyetNhap");
            }

            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var sp = Db.SanPham.Find(id);
                    if (sp == null || Db.BienTheSanPham.Any(row => row.MaSanPhamGoc == id)) return HttpNotFound();
                    if (sp.SoLuongTon > int.MaxValue - soLuong.Value)
                    {
                        TempData["Loi"] = "Tồn sau nhập vượt giới hạn.";
                        return RedirectToAction("LichSu", new { id });
                    }
                    sp.SoLuongTon += soLuong.Value;
                    QuanLyKho.Ghi(Db, sp, soLuong.Value, "Nhap", TaiKhoanHienTai.MaTaiKhoan, DateTime.Now, ghiChu: ghiChuSach.Length > 0 ? ghiChuSach : null);
                    Db.SaveChanges();
                    giaoDich.Commit();
                }
                TempData["ThongBao"] = "Đã nhập hàng.";
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Kho đang được cập nhật. Vui lòng kiểm tra số lượng và thử lại.";
            }
            return RedirectToAction("LichSu", new { id });
        }

        [HttpGet]
        public ActionResult TaoPhieuNhap(string ids = null)
        {
            var tatCaHang = Db.SanPham.AsNoTracking()
                .Where(sp => !Db.BienTheSanPham.Any(bt => bt.MaSanPhamGoc == sp.MaSanPham))
                .Include(sp => sp.Loai)
                .OrderBy(sp => sp.SoLuongTon)
                .ThenBy(sp => sp.TenSanPham)
                .ToList();

            var maChon = new HashSet<int>();
            if (!string.IsNullOrWhiteSpace(ids))
            {
                foreach (var phan in ids.Split(','))
                {
                    int ma;
                    if (int.TryParse(phan.Trim(), out ma) && ma > 0)
                        maChon.Add(ma);
                }
            }

            ViewBag.TatCaHang = tatCaHang;
            ViewBag.SanPhamDaChon = tatCaHang.Where(sp => maChon.Contains(sp.MaSanPham)).ToList();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult TaoPhieuNhap(int[] maSanPham, int[] soLuong, string ghiChu)
        {
            var lyDo = (ghiChu ?? "").Trim();
            var danhSachHopLe = new Dictionary<int, int>();

            if (maSanPham != null && soLuong != null)
            {
                var soDong = Math.Min(maSanPham.Length, soLuong.Length);
                for (var i = 0; i < soDong; i++)
                {
                    if (maSanPham[i] > 0 && soLuong[i] > 0)
                    {
                        if (danhSachHopLe.ContainsKey(maSanPham[i]))
                            danhSachHopLe[maSanPham[i]] += soLuong[i];
                        else
                            danhSachHopLe[maSanPham[i]] = soLuong[i];
                    }
                }
            }

            if (danhSachHopLe.Count == 0 || lyDo.Length == 0 || lyDo.Length > 500)
            {
                TempData["Loi"] = danhSachHopLe.Count == 0
                    ? "Vui lòng chọn ít nhất một sản phẩm và nhập số lượng dương."
                    : (lyDo.Length == 0
                        ? "Bắt buộc nhập lý do / ghi chú nhập hàng trước khi gửi yêu cầu."
                        : "Lý do / ghi chú nhập hàng tối đa 500 ký tự.");
                var idsQuery = danhSachHopLe.Count > 0 ? string.Join(",", danhSachHopLe.Keys) : null;
                return RedirectToAction("TaoPhieuNhap", new { ids = idsQuery });
            }

            var maList = danhSachHopLe.Keys.ToList();
            var sanPhamDb = Db.SanPham.AsNoTracking()
                .Where(sp => maList.Contains(sp.MaSanPham) && !Db.BienTheSanPham.Any(bt => bt.MaSanPhamGoc == sp.MaSanPham))
                .ToList();

            var chiTiet = sanPhamDb
                .OrderBy(sp => sp.TenSanPham)
                .Select(sp => new ChiTietPhieuNhap
                {
                    MaSanPham = sp.MaSanPham,
                    TenSanPham = sp.TenSanPham,
                    DonViTinh = sp.DonViTinh,
                    TonKhiTao = sp.SoLuongTon,
                    SoLuongNhap = danhSachHopLe[sp.MaSanPham]
                })
                .ToList();

            if (chiTiet.Count == 0)
            {
                TempData["Loi"] = "Không tìm thấy sản phẩm hợp lệ để tạo phiếu nhập kho.";
                return RedirectToAction("TaoPhieuNhap");
            }

            try
            {
                var phieu = new YeuCauNhapKhoService().TaoPhieu(TaiKhoanHienTai, lyDo, chiTiet);
                TempData["ThongBao"] = "Đã gửi phiếu yêu cầu nhập kho #PN-" + phieu.MaPhieu.ToString("D3") + " (" + chiTiet.Count + " sản phẩm) chờ Quản trị viên duyệt.";
                return RedirectToAction("DuyetNhap");
            }
            catch (InvalidOperationException ex)
            {
                TempData["Loi"] = ex.Message;
                return RedirectToAction("TaoPhieuNhap", new { ids = string.Join(",", maList) });
            }
        }

        [HttpGet]
        public ActionResult DuyetNhap(string trangThai = null)
        {
            var laAdmin = TaiKhoanHienTai.Quyen == QuyenTaiKhoan.Admin;
            var service = new YeuCauNhapKhoService();
            var tatCa = service.LayDanhSach(laAdmin ? (int?)null : TaiKhoanHienTai.MaTaiKhoan);

            ViewBag.LaAdmin = laAdmin;
            ViewBag.SoChoDuyet = tatCa.Count(p => p.TrangThai == YeuCauNhapKhoService.ChoDuyet);
            ViewBag.SoDaDuyet = tatCa.Count(p => p.TrangThai == YeuCauNhapKhoService.DaDuyet);
            ViewBag.SoTuChoi = tatCa.Count(p => p.TrangThai == YeuCauNhapKhoService.TuChoiTrangThai);

            if (!string.IsNullOrEmpty(trangThai)
                && (trangThai == YeuCauNhapKhoService.ChoDuyet
                    || trangThai == YeuCauNhapKhoService.DaDuyet
                    || trangThai == YeuCauNhapKhoService.TuChoiTrangThai))
            {
                ViewBag.TrangThaiLoc = trangThai;
                tatCa = tatCa.Where(p => p.TrangThai == trangThai).ToList();
            }
            else
            {
                ViewBag.TrangThaiLoc = "";
            }

            var maSanPhamLienQuan = tatCa.SelectMany(p => p.ChiTiet).Select(c => c.MaSanPham).Distinct().ToList();
            ViewBag.TonHienTai = maSanPhamLienQuan.Count > 0
                ? Db.SanPham.AsNoTracking()
                    .Where(sp => maSanPhamLienQuan.Contains(sp.MaSanPham))
                    .ToDictionary(sp => sp.MaSanPham, sp => sp.SoLuongTon)
                : new Dictionary<int, int>();

            return View(tatCa);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult XacNhanDuyet(int id)
        {
            var chanQuyen = KiemTraQuyen(QuyenTaiKhoan.Admin);
            if (chanQuyen != null)
                return chanQuyen;

            var service = new YeuCauNhapKhoService();
            var phieu = service.LayTheoMa(id);
            if (phieu == null)
            {
                TempData["Loi"] = "Không tìm thấy phiếu nhập kho.";
                return RedirectToAction("DuyetNhap");
            }
            if (phieu.TrangThai != YeuCauNhapKhoService.ChoDuyet)
            {
                TempData["Loi"] = "Phiếu nhập kho này đã được xử lý trước đó.";
                return RedirectToAction("DuyetNhap");
            }

            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var now = DateTime.Now;
                    var ghiChuKho = "[Phiếu #PN-" + phieu.MaPhieu.ToString("D3") + " · " + phieu.TenNguoiTao + "] " + phieu.GhiChu;
                    if (ghiChuKho.Length > 255)
                        ghiChuKho = ghiChuKho.Substring(0, 255);

                    foreach (var dong in phieu.ChiTiet)
                    {
                        var sp = Db.SanPham.Find(dong.MaSanPham);
                        if (sp == null || Db.BienTheSanPham.Any(bt => bt.MaSanPhamGoc == dong.MaSanPham))
                            continue;
                        if (sp.SoLuongTon > int.MaxValue - dong.SoLuongNhap)
                        {
                            TempData["Loi"] = "Tồn kho của #" + sp.MaSanPham + " sau nhập vượt giới hạn.";
                            return RedirectToAction("DuyetNhap");
                        }
                        sp.SoLuongTon += dong.SoLuongNhap;
                        QuanLyKho.Ghi(Db, sp, dong.SoLuongNhap, "Nhap", TaiKhoanHienTai.MaTaiKhoan, now, ghiChu: ghiChuKho);
                    }

                    Db.SaveChanges();
                    giaoDich.Commit();
                }

                service.DanhDauDaDuyet(id, TaiKhoanHienTai);
                TempData["ThongBao"] = "Đã duyệt phiếu #PN-" + phieu.MaPhieu.ToString("D3") + " và cộng tồn kho thành công cho " + phieu.ChiTiet.Count + " sản phẩm.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Loi"] = ex.Message;
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Kho đang được cập nhật. Vui lòng thử lại.";
            }

            return RedirectToAction("DuyetNhap");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult TuChoiPhieu(int id, string lyDo)
        {
            var chanQuyen = KiemTraQuyen(QuyenTaiKhoan.Admin);
            if (chanQuyen != null)
                return chanQuyen;

            try
            {
                var phieu = new YeuCauNhapKhoService().TuChoi(id, TaiKhoanHienTai, lyDo);
                TempData["ThongBao"] = "Đã từ chối phiếu nhập kho #PN-" + phieu.MaPhieu.ToString("D3") + ".";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Loi"] = ex.Message;
            }

            return RedirectToAction("DuyetNhap");
        }

        [HttpGet]
        public ActionResult LichSu(int id, int trang = 1)
        {
            const int moiTrang = 30;
            var sp = Db.SanPham.AsNoTracking().Include(row => row.Loai).SingleOrDefault(row => row.MaSanPham == id);
            if (sp == null || Db.BienTheSanPham.Any(row => row.MaSanPhamGoc == id)) return HttpNotFound();
            var truyVan = Db.LichSuKho.AsNoTracking().Where(row => row.MaSanPham == id);
            var tongDong = truyVan.Count();
            var tongTrang = Math.Max(1, (tongDong + moiTrang - 1) / moiTrang);
            trang = Math.Max(1, Math.Min(trang, tongTrang));
            var dong = truyVan
                .OrderByDescending(row => row.ThoiDiem).ThenByDescending(row => row.MaLichSu)
                .Skip((trang - 1) * moiTrang).Take(moiTrang).ToList();
            ViewBag.SanPham = sp;
            ViewBag.LaAdmin = TaiKhoanHienTai.Quyen == QuyenTaiKhoan.Admin;
            ViewBag.Trang = trang;
            ViewBag.TongTrang = tongTrang;
            ViewBag.TongDong = tongDong;
            ViewBag.KichThuocTrang = moiTrang;
            ViewBag.CoTrangSau = trang < tongTrang;
            return View(dong);
        }
    }
}
