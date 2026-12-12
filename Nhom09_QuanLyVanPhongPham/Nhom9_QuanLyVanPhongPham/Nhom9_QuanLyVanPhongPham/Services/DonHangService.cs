using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class DonHangService
    {
        private const decimal TongTienToiDa = 9999999999999999.99m;
        private const string LoiMaDaDung = "Bạn đã dùng mã giảm giá này cho một đơn hàng.";
        public const decimal MienPhiTu = 300000m;
        public const decimal PhiTieuChuan = 25000m;

        public static decimal TinhPhiVanChuyen(decimal tienHang)
        {
            return tienHang >= MienPhiTu ? 0m : PhiTieuChuan;
        }

        private readonly CuaHangDb db;

        public DonHangService(CuaHangDb db)
        {
            this.db = db;
        }

        public static string ChuanHoaMa(string ma) => string.IsNullOrWhiteSpace(ma) ? null : ma.Trim().ToUpperInvariant();

        public MaGiamGia DocMaGiamGia(string ma, int maTaiKhoan, decimal tienHang, DateTime hienTai, bool theoDoi = false)
        {
            if (ma == null) return null;
            // Đơn đặt bằng phiên bản cũ có thể chưa có dòng trong MaGiamGiaSuDung.
            if (db.MaGiamGiaSuDung.Any(x => x.Ma == ma && x.MaTaiKhoan == maTaiKhoan)
                || db.DonHang.Any(don => don.MaTaiKhoan == maTaiKhoan && don.MaGiamGiaLucDat == ma
                    && don.TrangThai != TrangThaiDonHang.DaHuy))
                throw new LoiDonHang(LoiMaDaDung);
            var query = theoDoi ? db.MaGiamGia.AsQueryable() : db.MaGiamGia.AsNoTracking();
            var row = query.SingleOrDefault(x => x.Ma == ma);
            if (row == null || !row.TrangThai || row.HetHan <= hienTai || row.LuotDaDung >= row.LuotToiDa || tienHang < row.DonToiThieu)
                throw new LoiDonHang("Mã không khả dụng, hết hạn, hết lượt hoặc giỏ chưa đạt mức tối thiểu.");
            return row;
        }

        public static decimal TinhGiam(MaGiamGia ma, decimal tienHang)
        {
            if (ma == null) return 0m;
            var giam = ma.SoTien ?? Math.Round(tienHang * ((ma.PhanTram ?? 0m) / 100m), 2, MidpointRounding.AwayFromZero);
            return Math.Min(tienHang, giam);
        }

        public int DatHang(int maTaiKhoan, ThongTinDatHang thongTin, IReadOnlyDictionary<int, int> gio,
            IReadOnlyList<DongGioHang> baoGia, string maDaBaoGia, decimal giamDaBaoGia, decimal phiDaBaoGia)
        {
            using (var giaoDich = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                if (!db.TaiKhoan.Any(tk => tk.MaTaiKhoan == maTaiKhoan && tk.TrangThai && !tk.VaiTro && !tk.LaNhanVien))
                    throw new LoiDonHang("Tài khoản hiện không thể đặt hàng.");

                var thoiDiem = DateTime.Now;
                if (thongTin.NgayGiaoDuKien.HasValue && thongTin.NgayGiaoDuKien.Value.Date < thoiDiem.Date)
                    throw new LoiDonHang("Ngày giao mong muốn phải từ hôm nay trở đi.");

                var gioHienTai = new BangGia(db).DocGio(gio, thoiDiem);
                if (!gioHienTai.CoTheDat)
                    throw new LoiDonHang("Giỏ hàng có sản phẩm đã ngừng bán hoặc không đủ tồn kho.");
                var baoGiaTheoMa = baoGia?.ToDictionary(dong => dong.MaSanPham);
                if (baoGiaTheoMa == null || baoGiaTheoMa.Count != gioHienTai.Dong.Count
                    || gioHienTai.Dong.Any(moi => !baoGiaTheoMa.TryGetValue(moi.MaSanPham, out var cu)
                        || moi.SoLuong != cu.SoLuong || moi.MatHang.GiaBan != cu.MatHang.GiaBan
                        || moi.MatHang.TenSanPham != cu.MatHang.TenSanPham || moi.MatHang.TenTuyChon != cu.MatHang.TenTuyChon))
                    throw new LoiDonHang("Giỏ hàng hoặc giá đã thay đổi. Kiểm tra lại tổng tiền trước khi xác nhận.");

                var ma = ChuanHoaMa(thongTin.MaGiamGia);
                var voucher = DocMaGiamGia(ma, maTaiKhoan, gioHienTai.TongTien, thoiDiem, theoDoi: true);
                var giam = TinhGiam(voucher, gioHienTai.TongTien);
                var tienHang = gioHienTai.TongTien - giam;
                var phiVanChuyen = TinhPhiVanChuyen(tienHang);
                if (ma != maDaBaoGia || giam != giamDaBaoGia || phiVanChuyen != phiDaBaoGia)
                    throw new LoiDonHang("Mã giảm giá hoặc phí giao hàng đã thay đổi. Kiểm tra lại rồi xác nhận.");
                if (gioHienTai.TongTien > TongTienToiDa || tienHang + phiVanChuyen > TongTienToiDa)
                    throw new LoiDonHang("Tổng tiền vượt giới hạn lưu đơn. Hãy giảm số lượng trong giỏ.");

                var maSanPham = gio.Keys.ToArray();
                var sanPham = db.SanPham.Where(sp => maSanPham.Contains(sp.MaSanPham)).ToDictionary(sp => sp.MaSanPham);
                var don = new DonHang
                {
                    MaTaiKhoan = maTaiKhoan,
                    NgayDat = thoiDiem,
                    NgayGiaoDuKien = thongTin.NgayGiaoDuKien?.Date,
                    TenNguoiNhan = thongTin.TenNguoiNhan.Trim(),
                    SoDienThoaiNhan = thongTin.SoDienThoaiNhan.Trim(),
                    DiaChiNhan = thongTin.DiaChiNhan.Trim(),
                    GhiChu = thongTin.GhiChu?.Trim(),
                    TrangThai = TrangThaiDonHang.ChoXacNhan,
                    PhiVanChuyen = phiVanChuyen,
                    TongTien = tienHang + phiVanChuyen,
                    MaGiamGiaLucDat = ma,
                    TienGiamTheoMa = giam,
                    DaTruTon = true
                };
                foreach (var dong in gioHienTai.Dong)
                {
                    sanPham[dong.MaSanPham].SoLuongTon -= dong.SoLuong;
                    don.ChiTiet.Add(new ChiTietDonHang
                    {
                        MaSanPham = dong.MaSanPham,
                        TenSanPhamLucDat = dong.MatHang.TenSanPham,
                        TenTuyChonLucDat = dong.MatHang.TenTuyChon,
                        SoLuong = dong.SoLuong,
                        DonGia = dong.MatHang.GiaBan
                    });
                }
                don.LichSu.Add(TaoLichSu(maTaiKhoan, don.TrangThai, thoiDiem));
                db.DonHang.Add(don);
                if (voucher != null) voucher.LuotDaDung++;
                db.SaveChanges();
                if (voucher != null)
                    db.MaGiamGiaSuDung.Add(new MaGiamGiaSuDung
                    {
                        MaDonHang = don.MaDonHang,
                        Ma = voucher.Ma,
                        MaTaiKhoan = maTaiKhoan,
                        NgayDung = thoiDiem
                    });
                foreach (var dong in gioHienTai.Dong)
                    QuanLyKho.Ghi(db, sanPham[dong.MaSanPham], -dong.SoLuong, "Xuat", maTaiKhoan, thoiDiem, don);
                try
                {
                    db.SaveChanges();
                }
                catch (DbUpdateException ex) when (LaLoiTrungLuotDungMa(ex))
                {
                    throw new LoiDonHang(LoiMaDaDung);
                }
                giaoDich.Commit();
                return don.MaDonHang;
            }
        }

        public bool CapNhat(int maDonHang, int maQuanLy, string trangThaiHienTai, string trangThaiMoi)
        {
            using (var giaoDich = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                KiemTraQuanLy(maQuanLy);

                var don = db.DonHang.Find(maDonHang);
                if (don == null)
                    return false;
                if (don.TrangThai != trangThaiHienTai || !TrangThaiDonHang.TiepTheo(don.TrangThai).Contains(trangThaiMoi))
                    throw new LoiDonHang("Trạng thái đơn đã thay đổi hoặc không thể chuyển theo lựa chọn này.");

                if (trangThaiMoi == TrangThaiDonHang.DaHuy)
                    HoanKhiHuy(don, maQuanLy);

                var thoiDiem = DateTime.Now;
                if (don.TrangThai == TrangThaiDonHang.ChoXacNhan && trangThaiMoi == TrangThaiDonHang.DangGiao)
                {
                    LuuTrangThai(don, maQuanLy, TrangThaiDonHang.DaXacNhan, thoiDiem);
                    LuuTrangThai(don, maQuanLy, TrangThaiDonHang.DangGiao, thoiDiem.AddSeconds(1));
                }
                else
                {
                    LuuTrangThai(don, maQuanLy, trangThaiMoi, thoiDiem);
                }
                db.SaveChanges();
                giaoDich.Commit();
                return true;
            }
        }

        public bool KhachHuy(int maDonHang, int maKhach, string lyDo)
        {
            if (string.IsNullOrWhiteSpace(lyDo) || lyDo.Trim().Length > 500)
                throw new LoiDonHang("Nhập lý do hủy, tối đa 500 ký tự.");

            using (var giaoDich = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                if (!db.TaiKhoan.Any(tk => tk.MaTaiKhoan == maKhach && tk.TrangThai && !tk.VaiTro && !tk.LaNhanVien))
                    throw new LoiDonHang("Tài khoản hiện không thể hủy đơn.");
                var don = db.DonHang.SingleOrDefault(row => row.MaDonHang == maDonHang && row.MaTaiKhoan == maKhach);
                if (don == null)
                    return false;
                if (don.TrangThai != TrangThaiDonHang.ChoXacNhan)
                    throw new LoiDonHang("Chỉ có thể hủy đơn đang chờ xác nhận.");

                HoanKhiHuy(don, maKhach);
                LuuTrangThai(don, maKhach, TrangThaiDonHang.DaHuy, DateTime.Now, lyDo.Trim());
                db.SaveChanges();
                giaoDich.Commit();
                return true;
            }
        }

        private void HoanKhiHuy(DonHang don, int maTaiKhoan)
        {
            HoanTon(don, maTaiKhoan);
            if (don.MaGiamGiaLucDat == null)
                return;

            var luotDung = db.MaGiamGiaSuDung.Find(don.MaDonHang);
            if (luotDung != null)
                db.MaGiamGiaSuDung.Remove(luotDung);

            var voucher = db.MaGiamGia.Find(don.MaGiamGiaLucDat);
            if (voucher != null && voucher.LuotDaDung > 0)
                voucher.LuotDaDung--;
        }

        private void HoanTon(DonHang don, int maTaiKhoan)
        {
            if (!don.DaTruTon)
                return;

            var chiTiet = db.ChiTietDonHang.Where(ct => ct.MaDonHang == don.MaDonHang).ToList();
            var ma = chiTiet.Select(ct => ct.MaSanPham).ToArray();
            var sanPham = db.SanPham.Where(sp => ma.Contains(sp.MaSanPham)).ToDictionary(sp => sp.MaSanPham);
            foreach (var dong in chiTiet)
            {
                var sp = sanPham[dong.MaSanPham];
                if (sp.SoLuongTon > int.MaxValue - dong.SoLuong)
                    throw new LoiDonHang("Không thể hoàn tồn vì số lượng vượt giới hạn.");
                sp.SoLuongTon += dong.SoLuong;
                QuanLyKho.Ghi(db, sp, dong.SoLuong, "Hoan", maTaiKhoan, DateTime.Now, don);
            }
            don.DaTruTon = false;
        }

        public int GiaoHangNhieuDon(int maQuanLy, int[] maDon)
        {
            using (var giaoDich = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                KiemTraQuanLy(maQuanLy);
                var cacDon = db.DonHang.Where(don => maDon.Contains(don.MaDonHang))
                    .OrderBy(don => don.MaDonHang).ToList();
                if (cacDon.Count != maDon.Length || cacDon.Any(don => don.TrangThai != TrangThaiDonHang.ChoXacNhan && don.TrangThai != TrangThaiDonHang.DaXacNhan))
                    throw new LoiDonHang("Có đơn đã đổi trạng thái hoặc không còn tồn tại. Kiểm tra danh sách rồi chọn lại.");

                var thoiDiem = DateTime.Now;
                foreach (var don in cacDon)
                {
                    if (don.TrangThai == TrangThaiDonHang.ChoXacNhan)
                    {
                        LuuTrangThai(don, maQuanLy, TrangThaiDonHang.DaXacNhan, thoiDiem);
                        LuuTrangThai(don, maQuanLy, TrangThaiDonHang.DangGiao, thoiDiem.AddSeconds(1));
                    }
                    else
                    {
                        LuuTrangThai(don, maQuanLy, TrangThaiDonHang.DangGiao, thoiDiem);
                    }
                }

                db.SaveChanges();
                giaoDich.Commit();
                return cacDon.Count;
            }
        }

        private void KiemTraQuanLy(int maQuanLy)
        {
            if (!db.TaiKhoan.Any(tk => tk.MaTaiKhoan == maQuanLy && tk.TrangThai && (tk.VaiTro || tk.LaNhanVien)))
                throw new LoiDonHang("Tài khoản hiện không có quyền quản lý đơn.");
        }

        private void LuuTrangThai(DonHang don, int maQuanLy, string trangThai, DateTime thoiDiem, string lyDo = null)
        {
            don.TrangThai = trangThai;
            if (trangThai == TrangThaiDonHang.HoanThanh)
                don.NgayHoanThanh = thoiDiem;

            var lichSu = TaoLichSu(maQuanLy, trangThai, thoiDiem);
            lichSu.MaDonHang = don.MaDonHang;
            lichSu.LyDo = lyDo;
            db.LichSuTrangThaiDonHang.Add(lichSu);
        }

        private static LichSuTrangThaiDonHang TaoLichSu(int maTaiKhoan, string trangThai, DateTime thoiDiem)
        {
            return new LichSuTrangThaiDonHang { MaTaiKhoan = maTaiKhoan, TrangThai = trangThai, ThoiDiem = thoiDiem };
        }

        private static bool LaLoiTrungLuotDungMa(Exception ex)
        {
            for (var loi = ex; loi != null; loi = loi.InnerException)
            {
                if (loi is SqlException sql && sql.Errors.Cast<SqlError>().Any(loiSql =>
                    (loiSql.Number == 2601 || loiSql.Number == 2627)
                    && loiSql.Message.Contains("UQ_MaGiamGiaSuDung_Ma_TaiKhoan")))
                    return true;
            }
            return false;
        }

        public static bool LaLoiKhoa(Exception ex)
        {
            for (var loi = ex; loi != null; loi = loi.InnerException)
            {
                if (loi is SqlException sql && (sql.Number == 1205 || sql.Number == 1222))
                    return true;
            }
            return false;
        }
    }

    public class LoiDonHang : Exception
    {
        public LoiDonHang(string thongBao) : base(thongBao) { }
    }
}
