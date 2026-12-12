using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class QuanLyDonHangController : CuaHangController
    {
        private const int SoDonMoiTrang = 20;

        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result == null)
                context.Result = KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien);
        }

        [HttpGet]
        public ActionResult Index(BoLocDonHang boLoc, bool xuatCsv = false)
        {
            boLoc = boLoc ?? new BoLocDonHang();
            boLoc.TuKhoa = boLoc.TuKhoa?.Trim();
            boLoc.NguoiNhan = boLoc.NguoiNhan?.Trim();

            IQueryable<DonHang> danhSach = Db.DonHang.AsNoTracking();
            if (!string.IsNullOrEmpty(boLoc.TuKhoa))
            {
                var tuKhoa = boLoc.TuKhoa;
                var maChuoi = tuKhoa.StartsWith("#") ? tuKhoa.Substring(1).Trim() : tuKhoa;
                if (int.TryParse(maChuoi, out var maTim) && maTim > 0)
                {
                    danhSach = danhSach.Where(don => don.MaDonHang == maTim
                        || don.TenNguoiNhan.Contains(tuKhoa)
                        || don.SoDienThoaiNhan.Contains(tuKhoa));
                }
                else
                {
                    danhSach = danhSach.Where(don => don.TenNguoiNhan.Contains(tuKhoa)
                        || don.SoDienThoaiNhan.Contains(tuKhoa));
                }
            }
            if (boLoc.MaDon.HasValue)
                danhSach = danhSach.Where(don => don.MaDonHang == boLoc.MaDon.Value);
            if (boLoc.MaTaiKhoan.HasValue)
                danhSach = danhSach.Where(don => don.MaTaiKhoan == boLoc.MaTaiKhoan.Value);
            if (boLoc.MaSanPham.HasValue)
            {
                var ma = boLoc.MaSanPham.Value;
                danhSach = danhSach.Where(don => don.ChiTiet.Any(ct => ct.MaSanPham == ma
                    || Db.BienTheSanPham.Any(bt => bt.MaSanPham == ct.MaSanPham && bt.MaSanPhamGoc == ma)));
            }
            if (boLoc.MaLoai.HasValue)
                danhSach = danhSach.Where(don => don.ChiTiet.Any(ct => ct.SanPham.MaLoai == boLoc.MaLoai.Value));

            if (!string.IsNullOrEmpty(boLoc.NguoiNhan))
            {
                var tuKhoa = boLoc.NguoiNhan;
                danhSach = danhSach.Where(don => don.TenNguoiNhan.Contains(tuKhoa) || don.SoDienThoaiNhan.Contains(tuKhoa));
            }
            if (boLoc.TuNgay.HasValue && boLoc.DenNgay.HasValue && boLoc.TuNgay.Value.Date > boLoc.DenNgay.Value.Date)
                ModelState.AddModelError("", "Từ ngày không được sau đến ngày.");
            if (boLoc.TuNgay.HasValue)
            {
                var dau = boLoc.TuNgay.Value.Date;
                danhSach = danhSach.Where(don => don.NgayDat >= dau);
            }
            if (boLoc.DenNgay.HasValue && boLoc.DenNgay.Value.Date < DateTime.MaxValue.Date)
            {
                var sau = boLoc.DenNgay.Value.Date.AddDays(1);
                danhSach = danhSach.Where(don => don.NgayDat < sau);
            }

            var thongKe = danhSach.GroupBy(don => don.TrangThai)
                .Select(nhom => new { Ma = nhom.Key, SoDon = nhom.Count() })
                .ToDictionary(nhom => nhom.Ma, nhom => nhom.SoDon);

            if (thongKe.TryGetValue(TrangThaiDonHang.DaXacNhan, out var soDaXacNhanCu))
            {
                thongKe[TrangThaiDonHang.ChoXacNhan] =
                    (thongKe.ContainsKey(TrangThaiDonHang.ChoXacNhan) ? thongKe[TrangThaiDonHang.ChoXacNhan] : 0) + soDaXacNhanCu;
                thongKe.Remove(TrangThaiDonHang.DaXacNhan);
            }

            if (string.Equals(boLoc.TrangThai, TrangThaiDonHang.DaXacNhan, StringComparison.OrdinalIgnoreCase))
                boLoc.TrangThai = TrangThaiDonHang.ChoXacNhan;

            if (!string.IsNullOrEmpty(boLoc.TrangThai) && TrangThaiDonHang.Ten.ContainsKey(boLoc.TrangThai))
            {
                if (boLoc.TrangThai == TrangThaiDonHang.ChoXacNhan)
                    danhSach = danhSach.Where(don => don.TrangThai == TrangThaiDonHang.ChoXacNhan || don.TrangThai == TrangThaiDonHang.DaXacNhan);
                else
                    danhSach = danhSach.Where(don => don.TrangThai == boLoc.TrangThai);
            }
            else
                boLoc.TrangThai = null;

            if (xuatCsv && ModelState.IsValid)
                return TepCsv.Tao("don-hang.csv",
                    new[] { "Mã đơn", "Ngày đặt", "Mã tài khoản", "Người nhận", "Điện thoại", "Trạng thái", "Tổng thanh toán" },
                    danhSach.OrderByDescending(don => don.NgayDat).ThenByDescending(don => don.MaDonHang)
                        .ToList().Select(don => new object[] { don.MaDonHang, don.NgayDat.ToString("yyyy-MM-dd HH:mm:ss"),
                            don.MaTaiKhoan, don.TenNguoiNhan, don.SoDienThoaiNhan, TrangThaiDonHang.HienThi(don.TrangThai), don.TongTien }));

            var tongSoDon = danhSach.Count();
            var soTrang = Math.Max(1, (tongSoDon + SoDonMoiTrang - 1) / SoDonMoiTrang);
            var trang = Math.Min(TrangHopLe(boLoc.Trang), soTrang);

            var ketQua = danhSach.OrderByDescending(don => don.NgayDat).ThenByDescending(don => don.MaDonHang)
                .Skip((trang - 1) * SoDonMoiTrang).Take(SoDonMoiTrang)
                .Include(don => don.ChiTiet.Select(ct => ct.SanPham)).ToList();

            return View(new DanhSachQuanLyDonHang
            {
                BoLoc = boLoc,
                SoDonTheoTrangThai = thongKe,
                DonHang = ketQua,
                Trang = trang,
                SoTrang = soTrang,
                TongSoDon = tongSoDon,
                KichThuocTrang = SoDonMoiTrang,
                CoTrangSau = trang < soTrang
            });
        }

        [HttpGet]
        public ActionResult XemNhanh(int? id, string returnUrl)
        {
            if (!id.HasValue)
                return HttpNotFound();
            var don = Db.DonHang.AsNoTracking()
                .Include(dh => dh.ChiTiet.Select(ct => ct.SanPham))
                .Include(dh => dh.LichSu.Select(ls => ls.NguoiThucHien))
                .SingleOrDefault(dh => dh.MaDonHang == id.Value);
            if (don == null)
                return HttpNotFound();
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            return PartialView("_XemNhanhDonHang", don);
        }

        [HttpGet]
        public ActionResult TongHop(string cachGomNhom, string trangThai, int? trang)
        {
            var don = Db.DonHang.AsNoTracking().AsQueryable();
            if (string.Equals(trangThai, TrangThaiDonHang.DaXacNhan, StringComparison.OrdinalIgnoreCase))
                trangThai = TrangThaiDonHang.ChoXacNhan;
            if (!string.IsNullOrEmpty(trangThai) && TrangThaiDonHang.Ten.ContainsKey(trangThai))
            {
                if (trangThai == TrangThaiDonHang.ChoXacNhan)
                    don = don.Where(row => row.TrangThai == TrangThaiDonHang.ChoXacNhan || row.TrangThai == TrangThaiDonHang.DaXacNhan);
                else
                    don = don.Where(row => row.TrangThai == trangThai);
            }
            else
                trangThai = null;

            var chiTiet = Db.ChiTietDonHang.Where(ct => don.Any(row => row.MaDonHang == ct.MaDonHang));
            IQueryable<DongTongHopDon> tongHop;
            switch (cachGomNhom)
            {
                case "don":
                    tongHop = don.Select(row => new DongTongHopDon
                    {
                        Ma = row.MaDonHang,
                        Ten = row.TenNguoiNhan,
                        SoDon = 1,
                        TongSoLuong = row.ChiTiet.Sum(ct => (long?)ct.SoLuong) ?? 0L
                    });
                    break;
                case "loai":
                    tongHop = chiTiet.GroupBy(ct => new { ct.SanPham.MaLoai, ct.SanPham.Loai.TenLoai })
                        .Select(nhom => new DongTongHopDon
                        {
                            Ma = nhom.Key.MaLoai,
                            Ten = nhom.Key.TenLoai,
                            SoDon = nhom.Select(ct => ct.MaDonHang).Distinct().Count(),
                            TongSoLuong = nhom.Sum(ct => (long)ct.SoLuong)
                        });
                    break;
                default:
                    cachGomNhom = "san-pham";
                    tongHop = chiTiet.GroupBy(ct => new { ct.MaSanPham, ct.SanPham.TenSanPham })
                        .Select(nhom => new DongTongHopDon
                        {
                            Ma = nhom.Key.MaSanPham,
                            Ten = nhom.Key.TenSanPham,
                            SoDon = nhom.Select(ct => ct.MaDonHang).Distinct().Count(),
                            TongSoLuong = nhom.Sum(ct => (long)ct.SoLuong)
                        });
                    break;
            }

            var tongDong = tongHop.Count();
            var soTrang = Math.Max(1, (tongDong + SoDonMoiTrang - 1) / SoDonMoiTrang);
            var trangHienTai = Math.Min(TrangHopLe(trang), soTrang);
            var ketQua = tongHop.OrderBy(row => row.Ma)
                .Skip((trangHienTai - 1) * SoDonMoiTrang)
                .Take(SoDonMoiTrang).ToList();

            return View(new TongHopDonHang
            {
                CachGomNhom = cachGomNhom,
                TrangThai = trangThai,
                Dong = ketQua,
                Trang = trangHienTai,
                SoTrang = soTrang,
                TongDong = tongDong,
                KichThuocTrang = SoDonMoiTrang,
                CoTrangSau = trangHienTai < soTrang
            });
        }

        private static int TrangHopLe(int? trang)
        {
            return Math.Max(1, Math.Min(trang ?? 1, int.MaxValue / SoDonMoiTrang));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GiaoHang(int[] maDonChon, BoLocDonHang boLoc)
        {
            boLoc = boLoc ?? new BoLocDonHang();
            if (maDonChon == null || maDonChon.Length == 0)
            {
                TempData["Loi"] = "Chọn ít nhất một đơn chờ xác nhận.";
            }
            else if (maDonChon.Length > SoDonMoiTrang || maDonChon.Any(ma => ma <= 0)
                || !ModelState.IsValidField(nameof(maDonChon)))
            {
                TempData["Loi"] = "Danh sách đơn đã chọn không hợp lệ.";
            }
            else
            {
                try
                {
                    var soDon = new DonHangService(Db).GiaoHangNhieuDon(TaiKhoanHienTai.MaTaiKhoan, maDonChon.Distinct().ToArray());
                    TempData["ThongBao"] = $"Đã chuyển {soDon} đơn sang Đang giao.";
                }
                catch (LoiDonHang ex)
                {
                    TempData["Loi"] = ex.Message;
                }
                catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
                {
                    TempData["Loi"] = "Trạng thái đang được cập nhật. Kiểm tra danh sách rồi thử lại.";
                }
            }

            return RedirectToAction("Index", new
            {
                boLoc.TrangThai,
                boLoc.TuKhoa,
                boLoc.MaDon,
                boLoc.MaTaiKhoan,
                boLoc.MaSanPham,
                boLoc.MaLoai,
                boLoc.NguoiNhan,
                TuNgay = boLoc.TuNgay?.ToString("yyyy-MM-dd"),
                DenNgay = boLoc.DenNgay?.ToString("yyyy-MM-dd"),
                boLoc.Trang
            });
        }

        [HttpGet]
        public ActionResult ChiTiet(int? id, string returnUrl)
        {
            var don = Db.DonHang.AsNoTracking()
                .Include(dh => dh.ChiTiet.Select(ct => ct.SanPham))
                .Include(dh => dh.LichSu.Select(ls => ls.NguoiThucHien))
                .SingleOrDefault(dh => dh.MaDonHang == id);
            if (don == null)
                return HttpNotFound();
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            ViewBag.GhiChuNhap = TempData["GhiChuNhap"] as string;
            return View(don);
        }

        [HttpGet]
        public ActionResult PhieuGiaoHang(int? id, string returnUrl)
        {
            var don = Db.DonHang.AsNoTracking()
                .Include(dh => dh.ChiTiet.Select(ct => ct.SanPham))
                .SingleOrDefault(dh => dh.MaDonHang == id);
            if (don == null)
                return HttpNotFound();
            ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            return View(don);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult LuuGhiChu(int id, string ghiChuNoiBo, string returnUrl)
        {
            var don = Db.DonHang.Find(id);
            if (don == null) return HttpNotFound();

            if (ghiChuNoiBo != null && ghiChuNoiBo.Trim().Length > 500)
            {
                TempData["Loi"] = "Ghi chú nội bộ tối đa 500 ký tự. Hãy rút gọn nội dung rồi lưu lại.";
                TempData["GhiChuNhap"] = ghiChuNoiBo;
            }
            else
            {
                don.GhiChuNoiBo = ghiChuNoiBo?.Trim();
                Db.SaveChanges();
                TempData["ThongBao"] = "Đã lưu ghi chú nội bộ.";
            }
            return RedirectToAction("ChiTiet", new { id, returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CapNhat(int? id, string trangThaiHienTai, string trangThaiMoi, string returnUrl)
        {
            if (!id.HasValue)
                return HttpNotFound();

            try
            {
                if (!new DonHangService(Db).CapNhat(id.Value, TaiKhoanHienTai.MaTaiKhoan, trangThaiHienTai, trangThaiMoi))
                    return HttpNotFound();
                TempData["ThongBao"] = $"Đã cập nhật đơn #{id.Value} sang trạng thái {TrangThaiDonHang.HienThi(trangThaiMoi)}.";
            }
            catch (LoiDonHang ex)
            {
                TempData["Loi"] = ex.Message;
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Trạng thái đang được cập nhật. Kiểm tra đơn rồi thử lại.";
            }

            return RedirectToAction("ChiTiet", new { id = id.Value, returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
        }
    }
}
