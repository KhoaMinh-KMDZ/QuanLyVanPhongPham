using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Hosting;
using Newtonsoft.Json;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class ChiTietPhieuNhap
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string DonViTinh { get; set; }
        public int TonKhiTao { get; set; }
        public int SoLuongNhap { get; set; }
    }

    public class PhieuNhapKho
    {
        public int MaPhieu { get; set; }
        public int MaNguoiTao { get; set; }
        public string TenDangNhapTao { get; set; }
        public string TenNguoiTao { get; set; }
        public string GhiChu { get; set; }
        public string TrangThai { get; set; } // "ChoDuyet" | "DaDuyet" | "TuChoi"
        public DateTime TaoLuc { get; set; }
        public int? MaNguoiDuyet { get; set; }
        public string TenNguoiDuyet { get; set; }
        public DateTime? DuyetLuc { get; set; }
        public string LyDoTuChoi { get; set; }
        public List<ChiTietPhieuNhap> ChiTiet { get; set; } = new List<ChiTietPhieuNhap>();
    }

    internal class KhoDuLieuPhieuNhap
    {
        public int MaPhieuTiepTheo { get; set; } = 1;
        public List<PhieuNhapKho> Phieu { get; set; } = new List<PhieuNhapKho>();
    }

    public class YeuCauNhapKhoService
    {
        public const string ChoDuyet = "ChoDuyet";
        public const string DaDuyet = "DaDuyet";
        public const string TuChoiTrangThai = "TuChoi";

        private static readonly object Khoa = new object();

        private static string DuongDanTep()
        {
            var thuMuc = HostingEnvironment.MapPath("~/App_Data/NhapKho")
                ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "NhapKho");
            if (!Directory.Exists(thuMuc))
                Directory.CreateDirectory(thuMuc);
            return Path.Combine(thuMuc, "yeu-cau-nhap.json");
        }

        private static KhoDuLieuPhieuNhap DocKho()
        {
            var duongDan = DuongDanTep();
            if (!File.Exists(duongDan))
                return new KhoDuLieuPhieuNhap();
            try
            {
                var noiDung = File.ReadAllText(duongDan);
                var kho = JsonConvert.DeserializeObject<KhoDuLieuPhieuNhap>(noiDung) ?? new KhoDuLieuPhieuNhap();
                if (kho.Phieu == null) kho.Phieu = new List<PhieuNhapKho>();
                return kho;
            }
            catch
            {
                return new KhoDuLieuPhieuNhap();
            }
        }

        private static void LuuKho(KhoDuLieuPhieuNhap kho)
        {
            var duongDan = DuongDanTep();
            var tepTam = duongDan + ".tmp";
            File.WriteAllText(tepTam, JsonConvert.SerializeObject(kho, Formatting.Indented));
            if (File.Exists(duongDan))
                File.Replace(tepTam, duongDan, null);
            else
                File.Move(tepTam, duongDan);
        }

        public List<PhieuNhapKho> LayDanhSach(int? chiCuaNhanVienId = null)
        {
            lock (Khoa)
            {
                var ds = DocKho().Phieu.AsEnumerable();
                if (chiCuaNhanVienId.HasValue)
                    ds = ds.Where(p => p.MaNguoiTao == chiCuaNhanVienId.Value);
                return ds
                    .OrderByDescending(p => p.TrangThai == ChoDuyet)
                    .ThenByDescending(p => p.TaoLuc)
                    .ThenByDescending(p => p.MaPhieu)
                    .ToList();
            }
        }

        public int DemChoDuyet(int? chiCuaNhanVienId = null)
        {
            lock (Khoa)
            {
                var ds = DocKho().Phieu.Where(p => p.TrangThai == ChoDuyet);
                if (chiCuaNhanVienId.HasValue)
                    ds = ds.Where(p => p.MaNguoiTao == chiCuaNhanVienId.Value);
                return ds.Count();
            }
        }

        public PhieuNhapKho LayTheoMa(int maPhieu)
        {
            lock (Khoa)
            {
                return DocKho().Phieu.FirstOrDefault(p => p.MaPhieu == maPhieu);
            }
        }

        public PhieuNhapKho TaoPhieu(TaiKhoan nguoiTao, string ghiChu, List<ChiTietPhieuNhap> chiTiet)
        {
            var lyDo = (ghiChu ?? "").Trim();
            if (lyDo.Length == 0)
                throw new InvalidOperationException("Bắt buộc nhập lý do / ghi chú nhập hàng trước khi gửi yêu cầu.");
            if (lyDo.Length > 500)
                throw new InvalidOperationException("Lý do / ghi chú nhập hàng tối đa 500 ký tự.");
            if (chiTiet == null || chiTiet.Count == 0)
                throw new InvalidOperationException("Chọn ít nhất một sản phẩm để tạo phiếu nhập kho.");
            if (chiTiet.Any(x => x.SoLuongNhap <= 0))
                throw new InvalidOperationException("Số lượng nhập của từng sản phẩm phải lớn hơn 0.");

            lock (Khoa)
            {
                var kho = DocKho();
                var phieu = new PhieuNhapKho
                {
                    MaPhieu = kho.MaPhieuTiepTheo++,
                    MaNguoiTao = nguoiTao.MaTaiKhoan,
                    TenDangNhapTao = nguoiTao.TenDangNhap,
                    TenNguoiTao = nguoiTao.HoTen,
                    GhiChu = lyDo,
                    TrangThai = ChoDuyet,
                    TaoLuc = DateTime.Now,
                    ChiTiet = chiTiet
                };
                kho.Phieu.Add(phieu);
                LuuKho(kho);
                return phieu;
            }
        }

        public PhieuNhapKho DanhDauDaDuyet(int maPhieu, TaiKhoan nguoiDuyet)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                var phieu = kho.Phieu.FirstOrDefault(p => p.MaPhieu == maPhieu);
                if (phieu == null)
                    throw new InvalidOperationException("Không tìm thấy phiếu nhập kho.");
                if (phieu.TrangThai != ChoDuyet)
                    throw new InvalidOperationException("Phiếu nhập kho này đã được xử lý trước đó.");

                phieu.TrangThai = DaDuyet;
                phieu.MaNguoiDuyet = nguoiDuyet.MaTaiKhoan;
                phieu.TenNguoiDuyet = nguoiDuyet.HoTen;
                phieu.DuyetLuc = DateTime.Now;
                LuuKho(kho);
                return phieu;
            }
        }

        public PhieuNhapKho TuChoi(int maPhieu, TaiKhoan nguoiDuyet, string lyDo)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                var phieu = kho.Phieu.FirstOrDefault(p => p.MaPhieu == maPhieu);
                if (phieu == null)
                    throw new InvalidOperationException("Không tìm thấy phiếu nhập kho.");
                if (phieu.TrangThai != ChoDuyet)
                    throw new InvalidOperationException("Phiếu nhập kho này đã được xử lý trước đó.");

                var lyDoSach = (lyDo ?? "").Trim();
                if (lyDoSach.Length > 300)
                    lyDoSach = lyDoSach.Substring(0, 300);

                phieu.TrangThai = TuChoiTrangThai;
                phieu.MaNguoiDuyet = nguoiDuyet.MaTaiKhoan;
                phieu.TenNguoiDuyet = nguoiDuyet.HoTen;
                phieu.DuyetLuc = DateTime.Now;
                phieu.LyDoTuChoi = string.IsNullOrEmpty(lyDoSach) ? "Quản trị viên từ chối yêu cầu nhập kho." : lyDoSach;
                LuuKho(kho);
                return phieu;
            }
        }
    }
}
