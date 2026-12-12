using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Hosting;
using Newtonsoft.Json;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class TinNhanHoTro
    {
        public int MaTinNhan { get; set; }
        public string Loai { get; set; } // "KhachHang" | "NhanVien" | "HeThong"
        public int? MaNguoiGui { get; set; }
        public string TenNguoiGui { get; set; }
        public string NoiDung { get; set; }
        public DateTime ThoiGian { get; set; }
    }

    public class HoiThoaiHoTro
    {
        public int MaHoiThoai { get; set; }
        public int MaKhachHang { get; set; }
        public string TenKhachHang { get; set; }
        public string SoDienThoaiKhach { get; set; }
        public int? MaNhanVienPhuTrach { get; set; }
        public string TenNhanVienPhuTrach { get; set; }
        public string SoDienThoaiNhanVien { get; set; }
        public DateTime TaoLuc { get; set; }
        public DateTime CapNhatLuc { get; set; }
        public int KhachChuaDoc { get; set; }
        public int NhanVienChuaDoc { get; set; }
        public List<TinNhanHoTro> TinNhan { get; set; } = new List<TinNhanHoTro>();
    }

    internal class KhoDuLieuHoTro
    {
        public int MaHoiThoaiTiepTheo { get; set; } = 1;
        public int MaTinNhanTiepTheo { get; set; } = 1;
        public List<HoiThoaiHoTro> HoiThoai { get; set; } = new List<HoiThoaiHoTro>();
    }

    public class HoTroChatService
    {
        private static readonly object Khoa = new object();

        private static string DuongDanTep()
        {
            var thuMuc = HostingEnvironment.MapPath("~/App_Data/HoTroKhachHang")
                ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "HoTroKhachHang");
            if (!Directory.Exists(thuMuc))
                Directory.CreateDirectory(thuMuc);
            return Path.Combine(thuMuc, "ho-tro.json");
        }

        private static KhoDuLieuHoTro DocKho()
        {
            var duongDan = DuongDanTep();
            if (!File.Exists(duongDan))
                return new KhoDuLieuHoTro();
            try
            {
                var noiDung = File.ReadAllText(duongDan);
                return JsonConvert.DeserializeObject<KhoDuLieuHoTro>(noiDung) ?? new KhoDuLieuHoTro();
            }
            catch
            {
                return new KhoDuLieuHoTro();
            }
        }

        private static void LuuKho(KhoDuLieuHoTro kho)
        {
            var duongDan = DuongDanTep();
            var tam = duongDan + ".tmp";
            File.WriteAllText(tam, JsonConvert.SerializeObject(kho, Formatting.Indented));
            if (File.Exists(duongDan))
                File.Replace(tam, duongDan, null);
            else
                File.Move(tam, duongDan);
        }

        private static HoiThoaiHoTro SaoChep(HoiThoaiHoTro nguon)
        {
            if (nguon == null) return null;
            return JsonConvert.DeserializeObject<HoiThoaiHoTro>(JsonConvert.SerializeObject(nguon));
        }

        public HoiThoaiHoTro DocCuaKhach(int maKhachHang, bool danhDauDaDoc = false)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                var ht = kho.HoiThoai.FirstOrDefault(x => x.MaKhachHang == maKhachHang);
                if (ht == null) return null;
                if (danhDauDaDoc && ht.KhachChuaDoc > 0)
                {
                    ht.KhachChuaDoc = 0;
                    LuuKho(kho);
                }
                return SaoChep(ht);
            }
        }

        public HoiThoaiHoTro KhachGuiTin(TaiKhoan khach, string noiDung)
        {
            var text = (noiDung ?? "").Trim();
            if (text.Length == 0 || text.Length > 1000)
                throw new InvalidOperationException("Nội dung tin nhắn cần từ 1 đến 1000 ký tự.");

            lock (Khoa)
            {
                var kho = DocKho();
                var bayGio = DateTime.Now;
                var ht = kho.HoiThoai.FirstOrDefault(x => x.MaKhachHang == khach.MaTaiKhoan);
                if (ht == null)
                {
                    ht = new HoiThoaiHoTro
                    {
                        MaHoiThoai = kho.MaHoiThoaiTiepTheo++,
                        MaKhachHang = khach.MaTaiKhoan,
                        TenKhachHang = khach.HoTen,
                        SoDienThoaiKhach = khach.SoDienThoai,
                        TaoLuc = bayGio,
                        CapNhatLuc = bayGio
                    };
                    kho.HoiThoai.Add(ht);
                }
                else
                {
                    if (!ht.MaNhanVienPhuTrach.HasValue)
                    {
                        var tinCuoiKhach = ht.TinNhan.LastOrDefault(m => m.Loai == "KhachHang");
                        var tinCuoiHeThong = ht.TinNhan.LastOrDefault(m => m.Loai == "HeThong");
                        var dangCho = tinCuoiKhach != null
                            && (tinCuoiHeThong == null || !tinCuoiHeThong.NoiDung.Contains("rời khỏi"));
                        if (dangCho)
                            throw new InvalidOperationException("Vui lòng chờ kết nối tới nhân viên hỗ trợ trước khi gửi thêm tin nhắn.");
                    }
                    ht.TenKhachHang = khach.HoTen;
                    ht.SoDienThoaiKhach = khach.SoDienThoai;
                }

                ht.TinNhan.Add(new TinNhanHoTro
                {
                    MaTinNhan = kho.MaTinNhanTiepTheo++,
                    Loai = "KhachHang",
                    MaNguoiGui = khach.MaTaiKhoan,
                    TenNguoiGui = khach.HoTen,
                    NoiDung = text,
                    ThoiGian = bayGio
                });

                // Nếu chưa có nhân viên tiếp nhận, tự động gửi thông báo trạng thái chờ kết nối
                if (!ht.MaNhanVienPhuTrach.HasValue)
                {
                    ht.TinNhan.Add(new TinNhanHoTro
                    {
                        MaTinNhan = kho.MaTinNhanTiepTheo++,
                        Loai = "HeThong",
                        MaNguoiGui = null,
                        TenNguoiGui = "Hệ thống",
                        NoiDung = "Vui lòng chờ kết nối tới nhân viên hỗ trợ.",
                        ThoiGian = bayGio
                    });
                }

                ht.CapNhatLuc = bayGio;
                ht.NhanVienChuaDoc++;
                ht.KhachChuaDoc = 0;
                LuuKho(kho);
                return SaoChep(ht);
            }
        }

        public List<HoiThoaiHoTro> DanhSachChoNhanVien()
        {
            lock (Khoa)
            {
                var kho = DocKho();
                return kho.HoiThoai
                    .OrderByDescending(x => x.CapNhatLuc)
                    .ThenByDescending(x => x.MaHoiThoai)
                    .Select(SaoChep)
                    .ToList();
            }
        }

        public int DemCanHoTro()
        {
            lock (Khoa)
            {
                var kho = DocKho();
                return kho.HoiThoai.Count(x => x.MaNhanVienPhuTrach == null || x.NhanVienChuaDoc > 0);
            }
        }

        public HoiThoaiHoTro DocChoNhanVien(int maHoiThoai, int maNhanVien)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                var ht = kho.HoiThoai.FirstOrDefault(x => x.MaHoiThoai == maHoiThoai);
                if (ht == null) return null;
                if ((ht.MaNhanVienPhuTrach == null || ht.MaNhanVienPhuTrach == maNhanVien) && ht.NhanVienChuaDoc > 0)
                {
                    ht.NhanVienChuaDoc = 0;
                    LuuKho(kho);
                }
                return SaoChep(ht);
            }
        }

        public HoiThoaiHoTro TiepNhan(int maHoiThoai, TaiKhoan nhanVien)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                var ht = kho.HoiThoai.FirstOrDefault(x => x.MaHoiThoai == maHoiThoai);
                if (ht == null)
                    throw new InvalidOperationException("Không tìm thấy cuộc trò chuyện này.");

                if (ht.MaNhanVienPhuTrach.HasValue && ht.MaNhanVienPhuTrach.Value != nhanVien.MaTaiKhoan)
                    throw new InvalidOperationException("Cuộc trò chuyện này đang được nhân viên " + ht.TenNhanVienPhuTrach + " hỗ trợ.");

                var bayGio = DateTime.Now;
                if (ht.MaNhanVienPhuTrach != nhanVien.MaTaiKhoan)
                {
                    ht.MaNhanVienPhuTrach = nhanVien.MaTaiKhoan;
                    ht.TenNhanVienPhuTrach = nhanVien.HoTen;
                    ht.SoDienThoaiNhanVien = nhanVien.SoDienThoai;
                    ht.TinNhan.Add(new TinNhanHoTro
                    {
                        MaTinNhan = kho.MaTinNhanTiepTheo++,
                        Loai = "HeThong",
                        MaNguoiGui = nhanVien.MaTaiKhoan,
                        TenNguoiGui = "Hệ thống",
                        NoiDung = "Nhân viên " + nhanVien.HoTen + " đã kết nối với khách hàng.",
                        ThoiGian = bayGio
                    });
                    ht.CapNhatLuc = bayGio;
                    ht.KhachChuaDoc++;
                }
                ht.NhanVienChuaDoc = 0;
                LuuKho(kho);
                return SaoChep(ht);
            }
        }

        public HoiThoaiHoTro NhanVienGuiTin(int maHoiThoai, TaiKhoan nhanVien, string noiDung)
        {
            var text = (noiDung ?? "").Trim();
            if (text.Length == 0 || text.Length > 1000)
                throw new InvalidOperationException("Nội dung tin nhắn cần từ 1 đến 1000 ký tự.");

            lock (Khoa)
            {
                var kho = DocKho();
                var ht = kho.HoiThoai.FirstOrDefault(x => x.MaHoiThoai == maHoiThoai);
                if (ht == null)
                    throw new InvalidOperationException("Không tìm thấy cuộc trò chuyện này.");
                if (ht.MaNhanVienPhuTrach != nhanVien.MaTaiKhoan)
                    throw new InvalidOperationException("Bạn cần xác nhận tiếp nhận cuộc trò chuyện trước khi nhắn tin.");

                var bayGio = DateTime.Now;
                ht.TinNhan.Add(new TinNhanHoTro
                {
                    MaTinNhan = kho.MaTinNhanTiepTheo++,
                    Loai = "NhanVien",
                    MaNguoiGui = nhanVien.MaTaiKhoan,
                    TenNguoiGui = nhanVien.HoTen,
                    NoiDung = text,
                    ThoiGian = bayGio
                });
                ht.CapNhatLuc = bayGio;
                ht.KhachChuaDoc++;
                ht.NhanVienChuaDoc = 0;
                LuuKho(kho);
                return SaoChep(ht);
            }
        }

        public HoiThoaiHoTro ThoatChat(int maHoiThoai, TaiKhoan nhanVien)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                var ht = kho.HoiThoai.FirstOrDefault(x => x.MaHoiThoai == maHoiThoai);
                if (ht == null)
                    throw new InvalidOperationException("Không tìm thấy cuộc trò chuyện này.");
                if (ht.MaNhanVienPhuTrach != nhanVien.MaTaiKhoan)
                    throw new InvalidOperationException("Bạn không còn phụ trách cuộc trò chuyện này.");

                var bayGio = DateTime.Now;
                ht.MaNhanVienPhuTrach = null;
                ht.TenNhanVienPhuTrach = null;
                ht.SoDienThoaiNhanVien = null;
                ht.TinNhan.Add(new TinNhanHoTro
                {
                    MaTinNhan = kho.MaTinNhanTiepTheo++,
                    Loai = "HeThong",
                    MaNguoiGui = nhanVien.MaTaiKhoan,
                    TenNguoiGui = "Hệ thống",
                    NoiDung = "Nhân viên " + nhanVien.HoTen + " đã rời khỏi cuộc trò chuyện.",
                    ThoiGian = bayGio
                });
                ht.CapNhatLuc = bayGio;
                LuuKho(kho);
                return SaoChep(ht);
            }
        }
    }
}
