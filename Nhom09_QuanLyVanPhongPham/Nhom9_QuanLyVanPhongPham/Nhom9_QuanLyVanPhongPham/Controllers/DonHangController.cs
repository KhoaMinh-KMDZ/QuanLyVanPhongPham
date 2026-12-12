using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [Authorize]
    public class DonHangController : CuaHangController
    {
        private class TrangXacNhan
        {
            public Guid Ma { get; set; }
            public IReadOnlyList<DongGioHang> Dong { get; set; }
            public string MaGiamGia { get; set; }
            public decimal TienGiam { get; set; }
            public decimal Phi { get; set; }
        }

        protected override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            if (context.Result == null)
                context.Result = KiemTraQuyen(QuyenTaiKhoan.KhachHang);
        }

        [HttpGet]
        public ActionResult Index(string trangThai, int? trang)
        {
            const int moiTrang = 10;
            int soTrang = Math.Max(1, Math.Min(trang ?? 1, int.MaxValue / moiTrang));
            var ma = TaiKhoanHienTai.MaTaiKhoan;
            var query = Db.DonHang.AsNoTracking().Where(dh => dh.MaTaiKhoan == ma);
            if (trangThai != null && TrangThaiDonHang.Ten.ContainsKey(trangThai))
                query = query.Where(dh => dh.TrangThai == trangThai);
            var don = query.OrderByDescending(dh => dh.NgayDat).ThenByDescending(dh => dh.MaDonHang)
                .Skip((soTrang - 1) * moiTrang).Take(moiTrang + 1).ToList();
            return View(new DonCuaToi
            {
                TrangThai = trangThai,
                Trang = soTrang,
                CoTrangSau = don.Count > moiTrang,
                DonHang = don.Take(moiTrang).ToList()
            });
        }

        [HttpGet]
        public ActionResult ChiTiet(int? id)
        {
            var ma = TaiKhoanHienTai.MaTaiKhoan;
            var don = Db.DonHang.AsNoTracking()
                .Include(dh => dh.ChiTiet.Select(ct => ct.SanPham))
                .Include(dh => dh.LichSu.Select(ls => ls.NguoiThucHien))
                .SingleOrDefault(dh => dh.MaDonHang == id && dh.MaTaiKhoan == ma);
            return HienThiDonCoAnh(don);
        }

        [HttpGet]
        public ActionResult DatHang()
        {
            var tk = TaiKhoanHienTai;
            return HienThiXacNhan(new ThongTinDatHang
            {
                TenNguoiNhan = tk.HoTen,
                SoDienThoaiNhan = tk.SoDienThoai,
                DiaChiNhan = tk.DiaChi
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DatHang([Bind(Include = "TenNguoiNhan,SoDienThoaiNhan,DiaChiNhan,NgayGiaoDuKien,GhiChu,MaXacNhan,MaGiamGia")]
            ThongTinDatHang model, bool apDung = false)
        {
            if (apDung)
            {
                foreach (var key in new[] { "TenNguoiNhan", "SoDienThoaiNhan", "DiaChiNhan" })
                    ModelState[key]?.Errors.Clear();
                return HienThiXacNhan(model);
            }
            // Hệ thống tự tính ngày nhận dự kiến (+3 ngày từ ngày đặt), không để khách tự chọn
            model.NgayGiaoDuKien = DateTime.Today.AddDays(3);
            ModelState.Remove("NgayGiaoDuKien");

            if (ModelState.IsValid)
            {
                var xacNhan = Session[KhoaBaoGia] as TrangXacNhan;
                if (xacNhan == null || xacNhan.Ma != model.MaXacNhan)
                {
                    ModelState.AddModelError("", "Phiên xác nhận đã thay đổi. Kiểm tra thông tin rồi xác nhận lại.");
                }
                else
                {
                    try
                    {
                        var ma = new DonHangService(Db).DatHang(TaiKhoanHienTai.MaTaiKhoan, model, Gio, xacNhan.Dong, xacNhan.MaGiamGia, xacNhan.TienGiam, xacNhan.Phi);
                        LamTrongGio();
                        return RedirectToAction("ThanhCong", new { id = ma });
                    }
                    catch (LoiDonHang ex)
                    {
                        ModelState.AddModelError("", ex.Message);
                    }
                    catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
                    {
                        ModelState.AddModelError("", "Hệ thống đang xử lý một thay đổi khác. Kiểm tra rồi xác nhận lại.");
                    }
                }
            }

            return HienThiXacNhan(model);
        }

        [HttpGet]
        public ActionResult ThanhCong(int? id)
        {
            var ma = TaiKhoanHienTai.MaTaiKhoan;
            var don = Db.DonHang.AsNoTracking().Include(dh => dh.ChiTiet.Select(ct => ct.SanPham))
                .SingleOrDefault(dh => dh.MaDonHang == id && dh.MaTaiKhoan == ma);
            return HienThiDonCoAnh(don);
        }

        private ActionResult HienThiDonCoAnh(DonHang don)
        {
            if (don == null)
                return HttpNotFound();

            var maThieuAnh = don.ChiTiet.Where(ct => ct.SanPham == null || string.IsNullOrWhiteSpace(ct.SanPham.HinhAnh)
                || ct.SanPham.HinhAnh == "~/Content/Images/van-phong-pham.svg")
                .Select(ct => ct.MaSanPham).ToArray();
            var anhGoc = maThieuAnh.Length == 0 ? new Dictionary<int, string>() : Db.BienTheSanPham.AsNoTracking()
                .Where(bt => maThieuAnh.Contains(bt.MaSanPham))
                .Select(bt => new { bt.MaSanPham, bt.SanPhamGoc.HinhAnh })
                .ToDictionary(bt => bt.MaSanPham, bt => bt.HinhAnh);
            ViewBag.AnhDonHang = don.ChiTiet.ToDictionary(ct => ct.MaSanPham,
                ct => anhGoc.TryGetValue(ct.MaSanPham, out var anh) && !string.IsNullOrWhiteSpace(anh)
                    ? anh : ct.SanPham?.HinhAnh);
            return View(don);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Huy(int id, string lyDo)
        {
            var maKhach = TaiKhoanHienTai.MaTaiKhoan;
            if (!Db.DonHang.Any(don => don.MaDonHang == id && don.MaTaiKhoan == maKhach))
                return HttpNotFound();

            try
            {
                if (!new DonHangService(Db).KhachHuy(id, maKhach, lyDo))
                    return HttpNotFound();
                TempData["ThongBao"] = "Đã hủy đơn hàng.";
            }
            catch (LoiDonHang ex)
            {
                TempData["Loi"] = ex.Message;
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                TempData["Loi"] = "Đơn đang được xử lý. Kiểm tra lại trạng thái rồi thử lại.";
            }
            return RedirectToAction("ChiTiet", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult MuaLai(int id)
        {
            var ma = TaiKhoanHienTai.MaTaiKhoan;
            var don = Db.DonHang.AsNoTracking().Include(dh => dh.ChiTiet)
                .SingleOrDefault(dh => dh.MaDonHang == id && dh.MaTaiKhoan == ma);
            if (don == null) return HttpNotFound();

            var gio = Gio;
            var giaHienTai = new BangGia(Db).LayMatHang(don.ChiTiet.Select(ct => ct.MaSanPham), DateTime.Now);
            int daThem = 0;
            var biGioiHan = new System.Collections.Generic.List<string>();
            foreach (var dong in don.ChiTiet.OrderBy(ct => ct.MaSanPham))
            {
                var ten = dong.TenSanPhamLucDat ?? ("Sản phẩm #" + dong.MaSanPham);
                if (!string.IsNullOrWhiteSpace(dong.TenTuyChonLucDat)) ten += " (" + dong.TenTuyChonLucDat + ")";
                gio.TryGetValue(dong.MaSanPham, out var dangCo);
                if (!giaHienTai.TryGetValue(dong.MaSanPham, out var hang)
                    || (!gio.ContainsKey(dong.MaSanPham) && gio.Count >= 100))
                {
                    biGioiHan.Add(ten + " (bỏ qua vì ngừng bán hoặc giỏ đầy)");
                    continue;
                }

                var them = Math.Max(0, Math.Min(dong.SoLuong, hang.SoLuongTon - dangCo));
                if (them < dong.SoLuong)
                    biGioiHan.Add(ten + (them == 0 ? " (bỏ qua vì không còn số lượng khả dụng)"
                        : " (chỉ thêm " + them + "/" + dong.SoLuong + ")"));
                if (them <= 0) continue;
                gio[dong.MaSanPham] = dangCo + them;
                daThem++;
            }
            if (daThem > 0)
            {
                LuuGio(gio);
                TempData["ThongBao"] = "Đã thêm " + daThem + " dòng hàng theo giá hiện tại.";
            }
            if (biGioiHan.Count > 0)
                TempData["Loi"] = string.Join("; ", biGioiHan) + ".";
            return RedirectToAction("Index", "GioHang");
        }

        private ActionResult HienThiXacNhan(ThongTinDatHang model)
        {
            var thoiDiem = DateTime.Now;
            model.NgayDatDuKien = thoiDiem.Date;
            model.NgayGiaoDuKien = thoiDiem.Date.AddDays(3);
            model.Gio = new BangGia(Db).DocGio(Gio, thoiDiem);
            if (!model.Gio.CoTheDat)
            {
                TempData["Loi"] = "Giỏ trống hoặc có sản phẩm không đủ tồn. Kiểm tra giỏ hàng trước khi đặt.";
                return RedirectToAction("Index", "GioHang");
            }

            var ma = DonHangService.ChuanHoaMa(model.MaGiamGia);
            bool maHopLe = true;
            try
            {
                var voucher = new DonHangService(Db).DocMaGiamGia(ma, TaiKhoanHienTai.MaTaiKhoan, model.Gio.TongTien, thoiDiem);
                model.TienGiamTheoMa = DonHangService.TinhGiam(voucher, model.Gio.TongTien);
            }
            catch (LoiDonHang ex)
            {
                ModelState.AddModelError(nameof(model.MaGiamGia), ex.Message);
                maHopLe = false;
            }
            model.PhiVanChuyen = DonHangService.TinhPhiVanChuyen(model.Gio.TongTien - model.TienGiamTheoMa);
            model.MaXacNhan = Guid.NewGuid();
            ModelState.Remove("MaXacNhan");
            Session[KhoaBaoGia] = maHopLe ? new TrangXacNhan
            {
                Ma = model.MaXacNhan, Dong = model.Gio.Dong, MaGiamGia = ma,
                TienGiam = model.TienGiamTheoMa, Phi = model.PhiVanChuyen
            } : null;

            // Tải danh sách mã giảm giá đang khả dụng để hiển thị bộ chọn voucher kiểu Shopee
            var maTaiKhoan = TaiKhoanHienTai.MaTaiKhoan;
            var maDaDung = new HashSet<string>(
                Db.MaGiamGiaSuDung.AsNoTracking().Where(x => x.MaTaiKhoan == maTaiKhoan).Select(x => x.Ma)
                    .Concat(Db.DonHang.AsNoTracking()
                        .Where(d => d.MaTaiKhoan == maTaiKhoan && d.MaGiamGiaLucDat != null && d.TrangThai != TrangThaiDonHang.DaHuy)
                        .Select(d => d.MaGiamGiaLucDat)),
                StringComparer.OrdinalIgnoreCase);

            var tongTienGio = model.Gio.TongTien;
            var voucherList = Db.MaGiamGia.AsNoTracking()
                .Where(v => v.TrangThai && v.HetHan > thoiDiem && v.LuotDaDung < v.LuotToiDa)
                .ToList()
                .Where(v => !maDaDung.Contains(v.Ma))
                .Select(v =>
                {
                    var duDieuKien = tongTienGio >= v.DonToiThieu;
                    return new VoucherKhaDung
                    {
                        Ma = v.Ma,
                        PhanTram = v.PhanTram,
                        SoTien = v.SoTien,
                        DonToiThieu = v.DonToiThieu,
                        HetHan = v.HetHan,
                        LuotConLai = Math.Max(0, v.LuotToiDa - v.LuotDaDung),
                        DuDieuKien = duDieuKien,
                        ThieuBaoNhieu = duDieuKien ? 0m : v.DonToiThieu - tongTienGio,
                        SoTienGiamDuKien = DonHangService.TinhGiam(v, tongTienGio),
                        DangApDung = maHopLe && !string.IsNullOrEmpty(ma) && string.Equals(v.Ma, ma, StringComparison.OrdinalIgnoreCase)
                    };
                })
                .OrderByDescending(v => v.DangApDung)
                .ThenByDescending(v => v.DuDieuKien)
                .ThenByDescending(v => v.SoTienGiamDuKien)
                .ThenBy(v => v.HetHan)
                .ToList();
            ViewBag.MaGiamGiaKhaDung = voucherList;

            return View("DatHang", model);
        }
    }
}
