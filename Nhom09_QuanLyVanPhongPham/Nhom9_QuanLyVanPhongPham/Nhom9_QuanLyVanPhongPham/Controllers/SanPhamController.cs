using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class SanPhamController : CuaHangController
    {
        [HttpGet]
        public ActionResult Index(string tuKhoa, int[] maLoai, string sapXep, decimal? tuGia, decimal? denGia,
            bool giamGia = false, bool conHang = false, int trang = 1, string[] thuongHieu = null)
        {
            const int moiTrang = 12;
            var cacLoai = (maLoai ?? new int[0]).Where(ma => ma > 0).Distinct().Take(50).ToArray();
            var cacThuongHieu = (thuongHieu ?? new string[0]).Select(ten => ten?.Trim())
                .Where(ten => !string.IsNullOrEmpty(ten) && ten.Length <= 100)
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(50).ToArray();
            tuKhoa = tuKhoa?.Trim();
            var danhMuc = new DanhMucHang(Db);
            var danhSach = danhMuc.DanhSachGoc;
            if (cacLoai.Length > 0)
                danhSach = danhSach.Where(sp => cacLoai.Contains(sp.MaLoai) ||
                    Db.LoaiSanPham.Any(loai => loai.MaLoai == sp.MaLoai && loai.MaLoaiCha.HasValue && cacLoai.Contains(loai.MaLoaiCha.Value)));

            if (!string.IsNullOrEmpty(tuKhoa))
            {
                var tuKhoaTimKiem = ChuanHoaTuKhoa(tuKhoa);
                if (tuKhoaTimKiem.Length == 0)
                    danhSach = danhSach.Where(sp => false);
                else
                {
                    var maGocTheoTuyChon = Db.BienTheSanPham.AsNoTracking()
                        .Select(bt => new { bt.MaSanPhamGoc, bt.TenTuyChon }).ToList()
                        .Where(bt => ChuanHoaTuKhoa(bt.TenTuyChon).Contains(tuKhoaTimKiem))
                        .Select(bt => bt.MaSanPhamGoc).Distinct().ToArray();
                    // EF6 thoát ký tự đặc biệt của LIKE khi dịch Contains với tham số.
                    danhSach = danhSach.Where(sp => sp.TenTimKiem.Contains(tuKhoaTimKiem)
                        || maGocTheoTuyChon.Contains(sp.MaSanPham));
                }
            }
            if (tuGia < 0 || denGia < 0 || (tuGia.HasValue && denGia.HasValue && tuGia > denGia))
                ModelState.AddModelError("", "Khoảng giá phải hợp lệ và lớn hơn hoặc bằng 0.");

            var hangTruocThuongHieu = ModelState.IsValid
                ? danhMuc.TomTat(danhSach.OrderBy(sp => sp.TenSanPham).ThenBy(sp => sp.MaSanPham).ToList())
                    .Where(sp => (!tuGia.HasValue || sp.GiaBan >= tuGia.Value) && (!denGia.HasValue || sp.GiaBan <= denGia.Value)
                        && (!giamGia || sp.GiaBan < sp.DonGia) && (!conHang || sp.SoLuongTon > 0)).ToList()
                : new List<MatHang>();

            // Gom nhóm thương hiệu trực tiếp từ danh sách sản phẩm sau khi áp dụng các bộ lọc khác (đẩy "Thương hiệu khác" xuống cuối)
            var thuongHieuTheoLoai = hangTruocThuongHieu
                .Where(sp => !string.IsNullOrWhiteSpace(sp.ThuongHieu))
                .GroupBy(sp => sp.ThuongHieu.Trim(), StringComparer.OrdinalIgnoreCase)
                .OrderBy(nhom => string.Equals(nhom.Key, "Thương hiệu khác", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .ThenBy(nhom => nhom.Key, StringComparer.CurrentCultureIgnoreCase)
                .Select(nhom => new ThuongHieuLoc { Ten = nhom.First().ThuongHieu.Trim(), SoSanPham = nhom.Count() })
                .ToList();

            foreach (var daChon in cacThuongHieu)
            {
                if (!thuongHieuTheoLoai.Any(x => string.Equals(x.Ten, daChon, StringComparison.OrdinalIgnoreCase)))
                    thuongHieuTheoLoai.Add(new ThuongHieuLoc { Ten = daChon, SoSanPham = 0 });
            }

            var hang = cacThuongHieu.Length > 0
                ? hangTruocThuongHieu.Where(sp => !string.IsNullOrWhiteSpace(sp.ThuongHieu)
                    && cacThuongHieu.Contains(sp.ThuongHieu.Trim(), StringComparer.OrdinalIgnoreCase)).ToList()
                : hangTruocThuongHieu;

            switch (sapXep)
            {
                case "gia-tang":
                    hang = hang.OrderBy(sp => sp.GiaBan).ToList();
                    break;
                case "gia-giam":
                    hang = hang.OrderByDescending(sp => sp.GiaBan).ToList();
                    break;
                case "moi-nhat":
                    hang = hang.OrderByDescending(sp => sp.MaSanPham).ToList();
                    break;
                case "ban-chay":
                    var soLuongBan =
                        (from ct in Db.ChiTietDonHang
                         where ct.DonHang.TrangThai == TrangThaiDonHang.HoanThanh
                         join bt in Db.BienTheSanPham on ct.MaSanPham equals bt.MaSanPham into bienThe
                         from bt in bienThe.DefaultIfEmpty()
                         group ct by ((int?)bt.MaSanPhamGoc ?? ct.MaSanPham) into nhom
                         select new { Ma = nhom.Key, Ban = nhom.Sum(ct => (long)ct.SoLuong) })
                        .ToDictionary(row => row.Ma, row => row.Ban);
                    hang = hang.OrderByDescending(sp => soLuongBan.TryGetValue(sp.MaSanPham, out var ban) ? ban : 0L)
                        .ThenBy(sp => sp.TenSanPham).ThenBy(sp => sp.MaSanPham).ToList();
                    break;
            }

            var soTrang = Math.Max(1, (hang.Count + moiTrang - 1) / moiTrang);
            trang = Math.Max(1, Math.Min(trang, soTrang));
            var trangHienTai = hang.Skip((trang - 1) * moiTrang).Take(moiTrang).ToList();
            new ThongTinTheService(Db).BoSungThongTinThe(trangHienTai);

            return View(new DanhSachSanPham
            {
                SanPham = trangHienTai, TuKhoa = tuKhoa, MaLoai = cacLoai.Length == 1 ? (int?)cacLoai[0] : null,
                SapXep = sapXep, CacLoai = cacLoai, TuGia = tuGia, DenGia = denGia, GiamGia = giamGia, ConHang = conHang,
                CacThuongHieu = cacThuongHieu, ThuongHieuTheoLoai = thuongHieuTheoLoai,
                Trang = trang, SoTrang = soTrang, TongKetQua = hang.Count
            });
        }

        [HttpGet]
        public ActionResult ChiTiet(int? id)
        {
            if (!id.HasValue)
                return HttpNotFound();

            var danhMuc = new DanhMucHang(Db);
            var sanPham = danhMuc.DanhSachGoc.Include(sp => sp.Loai).SingleOrDefault(sp => sp.MaSanPham == id.Value);
            if (sanPham == null)
                return HttpNotFound();

            var hinh = Db.HinhAnhSanPham.AsNoTracking().Where(ha => ha.MaSanPham == id.Value)
                .OrderBy(ha => ha.ThuTu).ThenBy(ha => ha.MaHinhAnh).ToList();
            if (!string.IsNullOrWhiteSpace(sanPham.HinhAnh)
                && !hinh.Any(ha => ha.DuongDan == sanPham.HinhAnh))
                hinh.Insert(0, new HinhAnhSanPham { DuongDan = sanPham.HinhAnh, ChuThich = sanPham.TenSanPham });

            var cungLoai = danhMuc.DanhSachGoc.Where(sp => sp.MaLoai == sanPham.MaLoai && sp.MaSanPham != id.Value)
                .OrderBy(sp => sp.TenSanPham).Take(6).ToList();
            var tuyChon = danhMuc.TuyChon(id.Value)
                .OrderBy(x => x.GiaBan)
                .ThenBy(x => x.TenTuyChon)
                .ToList();
            var khuyenMaiApDung = LayKhuyenMaiApDung(id.Value, tuyChon, DateTime.Now);
            var gia = tuyChon.Select(x => x.GiaBan).DefaultIfEmpty(sanPham.DonGia).Min();
            var khac = danhMuc.DanhSachGoc.Where(sp => sp.MaSanPham != id.Value).OrderBy(sp => sp.TenSanPham).ToList();
            var lienQuan = danhMuc.TomTat(cungLoai);
            var tatCaKhac = danhMuc.TomTat(khac);
            var theoGia = tatCaKhac.Where(x => x.SoLuongTon > 0 && x.GiaBan >= gia * .7m && x.GiaBan <= gia * 1.3m)
                .OrderBy(x => Math.Abs(x.GiaBan - gia)).Take(8).ToList();

            // Gộp thành một danh sách "Gợi ý sản phẩm" duy nhất tối đa 10 sản phẩm không trùng nhau
            var goiY = new List<MatHang>();
            var daCoGoiY = new HashSet<int>();
            foreach (var sp in lienQuan.Concat(theoGia).Concat(tatCaKhac.Where(x => x.SoLuongTon > 0)))
            {
                if (goiY.Count >= 10) break;
                if (daCoGoiY.Add(sp.MaSanPham))
                    goiY.Add(sp);
            }
            new ThongTinTheService(Db).BoSungThongTinThe(goiY);

            var thongKeDanhGia = Db.DanhGia.AsNoTracking()
                .Where(row => row.MaSanPham == id.Value)
                .GroupBy(row => row.MaSanPham)
                .Select(nhom => new
                {
                    SoLuot = nhom.Count(),
                    Diem = nhom.Average(row => (double)row.SoSao)
                })
                .SingleOrDefault();

            var tk = TaiKhoanHienTai;
            ViewBag.DaXemGanDay = DocDaXem(danhMuc, id.Value);
            return View(new ChiTietSanPham
            {
                SanPham = sanPham,
                TuyChon = tuyChon,
                HinhAnh = hinh,
                LienQuan = lienQuan,
                CungTamGia = theoGia,
                GoiY = goiY,
                KhuyenMaiApDung = khuyenMaiApDung,
                DiemDanhGia = thongKeDanhGia?.Diem,
                SoLuotDanhGia = thongKeDanhGia?.SoLuot ?? 0,
                DanhGia = Db.DanhGia.AsNoTracking().Include(row => row.TacGia).Where(row => row.MaSanPham == id.Value)
                    .OrderByDescending(row => row.NgayTao).ThenBy(row => row.MaTaiKhoan).Take(100).ToList(),
                PhanHoiDanhGia = new PhanHoiDanhGiaService().DocTheoSanPham(id.Value),
                CoTheDanhGia = tk != null && tk.Quyen == QuyenTaiKhoan.KhachHang
                    && !Db.DanhGia.Any(row => row.MaSanPham == id.Value && row.MaTaiKhoan == tk.MaTaiKhoan),
                MaTaiKhoanHienTai = tk?.MaTaiKhoan,
                LaQuanLyHoacNhanVien = tk != null && (tk.Quyen == QuyenTaiKhoan.Admin || tk.Quyen == QuyenTaiKhoan.NhanVien)
            });
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public ActionResult DanhGia(int id, int? soSao, string binhLuan)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.KhachHang);
            if (loi != null) return loi;
            if (!new DanhMucHang(Db).DanhSachGoc.Any(sp => sp.MaSanPham == id)) return HttpNotFound();
            int ma = TaiKhoanHienTai.MaTaiKhoan;
            if (!soSao.HasValue || soSao < 1 || soSao > 5 || string.IsNullOrWhiteSpace(binhLuan) || binhLuan.Trim().Length > 500)
                TempData["Loi"] = "Chọn 1 đến 5 sao và nhập bình luận tối đa 500 ký tự.";
            else if (Db.DanhGia.Any(row => row.MaSanPham == id && row.MaTaiKhoan == ma))
                TempData["Loi"] = "Bạn đã đánh giá sản phẩm này.";
            else
            {
                Db.DanhGia.Add(new DanhGia { MaSanPham = id, MaTaiKhoan = ma, SoSao = soSao.Value, BinhLuan = binhLuan.Trim(), NgayTao = DateTime.Now });
                try
                {
                    Db.SaveChanges();
                    TempData["ThongBao"] = "Đã gửi đánh giá.";
                }
                catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
                {
                    TempData["Loi"] = "Bạn đã đánh giá sản phẩm này.";
                }
            }
            return Redirect(Url.Action("ChiTiet", new { id }) + "#danh-gia");
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public ActionResult SuaDanhGia(int id, int? soSao, string binhLuan)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.KhachHang);
            if (loi != null) return loi;
            int ma = TaiKhoanHienTai.MaTaiKhoan;
            var cu = Db.DanhGia.SingleOrDefault(row => row.MaSanPham == id && row.MaTaiKhoan == ma);
            if (cu == null)
            {
                TempData["Loi"] = "Không tìm thấy đánh giá của bạn cho sản phẩm này.";
            }
            else if (!soSao.HasValue || soSao < 1 || soSao > 5 || string.IsNullOrWhiteSpace(binhLuan) || binhLuan.Trim().Length > 500)
            {
                TempData["Loi"] = "Chọn 1 đến 5 sao và nhập bình luận tối đa 500 ký tự.";
            }
            else
            {
                cu.SoSao = soSao.Value;
                cu.BinhLuan = binhLuan.Trim();
                cu.NgayTao = DateTime.Now;
                Db.SaveChanges();
                TempData["ThongBao"] = "Đã cập nhật đánh giá của bạn.";
            }
            return Redirect(Url.Action("ChiTiet", new { id }) + "#danh-gia");
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public ActionResult PhanHoiDanhGia(int id, int maTacGia, string noiDung)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien);
            if (loi != null) return loi;
            if (!Db.DanhGia.Any(row => row.MaSanPham == id && row.MaTaiKhoan == maTacGia))
            {
                TempData["Loi"] = "Đánh giá không tồn tại hoặc đã bị xóa.";
                return Redirect(Url.Action("ChiTiet", new { id }) + "#danh-gia");
            }
            try
            {
                new PhanHoiDanhGiaService().LuuPhanHoi(id, maTacGia, noiDung);
                TempData["ThongBao"] = "Đã gửi phản hồi dưới tên shop Góc Văn Phòng.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Loi"] = ex.Message;
            }
            return Redirect(Url.Action("ChiTiet", new { id }) + "#danh-gia");
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public ActionResult XoaDanhGia(int id, int maTacGia)
        {
            var loi = KiemTraQuyen(QuyenTaiKhoan.Admin, QuyenTaiKhoan.NhanVien);
            if (loi != null) return loi;
            var cu = Db.DanhGia.SingleOrDefault(row => row.MaSanPham == id && row.MaTaiKhoan == maTacGia);
            if (cu != null)
            {
                Db.DanhGia.Remove(cu);
                Db.SaveChanges();
                new PhanHoiDanhGiaService().XoaPhanHoi(id, maTacGia);
                TempData["ThongBao"] = "Đã xóa đánh giá.";
            }
            return Redirect(Url.Action("ChiTiet", new { id }) + "#danh-gia");
        }

        private bool DaMua(int id, int ma)
        {
            return Db.ChiTietDonHang.Any(ct => ct.DonHang.MaTaiKhoan == ma &&
                ct.DonHang.TrangThai == TrangThaiDonHang.HoanThanh &&
                (ct.MaSanPham == id || Db.BienTheSanPham.Any(bt => bt.MaSanPham == ct.MaSanPham && bt.MaSanPhamGoc == id)));
        }

        private IReadOnlyList<KhuyenMaiApDung> LayKhuyenMaiApDung(int maSanPhamGoc, IReadOnlyList<MatHang> tuyChon, DateTime thoiDiem)
        {
            if (tuyChon == null || tuyChon.Count == 0)
                return new KhuyenMaiApDung[0];

            var maApDung = tuyChon.Select(row => row.MaSanPham).Concat(new[] { maSanPhamGoc }).Distinct().ToArray();
            var tatCaKm = Db.SanPhamKhuyenMai.AsNoTracking()
                .Include(row => row.KhuyenMai)
                .Where(row => maApDung.Contains(row.MaSanPham)
                    && row.KhuyenMai.TrangThai
                    && row.KhuyenMai.NgayBatDau <= thoiDiem
                    && row.KhuyenMai.NgayKetThuc >= thoiDiem
                    && row.KhuyenMai.PhanTramGiam > 0)
                .ToList();

            if (tatCaKm.Count == 0)
                return new KhuyenMaiApDung[0];

            // Dùng đúng quy tắc chọn khuyến mãi của BangGia: mỗi tùy chọn lấy mức giảm cao nhất
            // giữa khuyến mãi của chính tùy chọn đó và khuyến mãi gắn trên sản phẩm gốc.
            var theoKhuyenMai = new Dictionary<int, Tuple<KhuyenMai, List<MatHang>>>();
            foreach (var opt in tuyChon)
            {
                var totNhat = tatCaKm
                    .Where(row => row.MaSanPham == opt.MaSanPham || row.MaSanPham == maSanPhamGoc)
                    .Select(row => row.KhuyenMai)
                    .OrderByDescending(km => km.PhanTramGiam)
                    .ThenBy(km => km.NgayKetThuc)
                    .ThenBy(km => km.MaKhuyenMai)
                    .FirstOrDefault();
                if (totNhat == null)
                    continue;

                if (!theoKhuyenMai.TryGetValue(totNhat.MaKhuyenMai, out var nhom))
                {
                    nhom = Tuple.Create(totNhat, new List<MatHang>());
                    theoKhuyenMai[totNhat.MaKhuyenMai] = nhom;
                }
                nhom.Item2.Add(opt);
            }

            var coNhieuTuyChon = tuyChon.Count > 1 && tuyChon.Any(row => !string.IsNullOrEmpty(row.TenTuyChon));
            return theoKhuyenMai.Values
                .OrderByDescending(row => row.Item1.PhanTramGiam)
                .ThenBy(row => row.Item1.NgayKetThuc)
                .ThenBy(row => row.Item1.MaKhuyenMai)
                .Select(row => new KhuyenMaiApDung
                {
                    MaKhuyenMai = row.Item1.MaKhuyenMai,
                    TenKhuyenMai = row.Item1.TenKhuyenMai,
                    PhanTramGiam = row.Item1.PhanTramGiam,
                    NgayKetThuc = row.Item1.NgayKetThuc,
                    PhamViTuyChon = coNhieuTuyChon && row.Item2.Count < tuyChon.Count
                        ? string.Join(", ", row.Item2.Select(x => x.TenTuyChon).Where(ten => !string.IsNullOrEmpty(ten)))
                        : null
                })
                .ToList();
        }

        private static string ChuanHoaTuKhoa(string tuKhoa)
        {
            var ketQua = new StringBuilder(tuKhoa.Length);
            foreach (var kyTu in tuKhoa.Normalize(NormalizationForm.FormD))
            {
                if (char.GetUnicodeCategory(kyTu) == UnicodeCategory.NonSpacingMark)
                    continue;
                var chuThuong = char.ToLowerInvariant(kyTu);
                ketQua.Append(chuThuong == 'đ' ? 'd' : chuThuong);
            }
            return ketQua.ToString();
        }
    }
}
