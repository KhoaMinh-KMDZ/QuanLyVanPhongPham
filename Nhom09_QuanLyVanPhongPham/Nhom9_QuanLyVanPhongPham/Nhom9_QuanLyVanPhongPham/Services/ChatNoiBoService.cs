using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using Newtonsoft.Json;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class TinNhanNoiBo
    {
        public int MaTinNhan { get; set; }
        public int MaNguoiGui { get; set; }
        public string TenDangNhapGui { get; set; }
        public string TenNguoiGui { get; set; }
        public string VaiTroGui { get; set; } // "Admin" | "NhanVien"
        public string NoiDung { get; set; }
        public List<int> MaNguoiDuocTag { get; set; } = new List<int>();
        public List<string> TenNguoiDuocTag { get; set; } = new List<string>();
        public DateTime ThoiGian { get; set; }
    }

    internal class KhoDuLieuChatNoiBo
    {
        public int MaTinNhanTiepTheo { get; set; } = 1;
        public List<TinNhanNoiBo> TinNhan { get; set; } = new List<TinNhanNoiBo>();
        public Dictionary<int, int> DaDocDenMa { get; set; } = new Dictionary<int, int>();
    }

    public class ChatNoiBoService
    {
        private static readonly object Khoa = new object();
        private const int ToiDaTinLuu = 250;

        private static string DuongDanTep()
        {
            var thuMuc = HostingEnvironment.MapPath("~/App_Data/ChatNoiBo")
                ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "ChatNoiBo");
            if (!Directory.Exists(thuMuc))
                Directory.CreateDirectory(thuMuc);
            return Path.Combine(thuMuc, "chat-noi-bo.json");
        }

        private static KhoDuLieuChatNoiBo DocKho()
        {
            var duongDan = DuongDanTep();
            if (!File.Exists(duongDan))
                return new KhoDuLieuChatNoiBo();
            try
            {
                var noiDung = File.ReadAllText(duongDan);
                var kho = JsonConvert.DeserializeObject<KhoDuLieuChatNoiBo>(noiDung) ?? new KhoDuLieuChatNoiBo();
                if (kho.TinNhan == null) kho.TinNhan = new List<TinNhanNoiBo>();
                if (kho.DaDocDenMa == null) kho.DaDocDenMa = new Dictionary<int, int>();
                return kho;
            }
            catch
            {
                return new KhoDuLieuChatNoiBo();
            }
        }

        private static void LuuKho(KhoDuLieuChatNoiBo kho)
        {
            var duongDan = DuongDanTep();
            var tepTam = duongDan + ".tmp";
            File.WriteAllText(tepTam, JsonConvert.SerializeObject(kho, Formatting.Indented));
            if (File.Exists(duongDan))
                File.Replace(tepTam, duongDan, null);
            else
                File.Move(tepTam, duongDan);
        }

        public List<TinNhanNoiBo> LayDanhSachTin(int maTaiKhoan, bool danhDauDaDoc, out int soChuaDoc, out int maDaDocTruoc)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                maDaDocTruoc = kho.DaDocDenMa.ContainsKey(maTaiKhoan) ? kho.DaDocDenMa[maTaiKhoan] : 0;
                var maMoiNhat = kho.TinNhan.Count > 0 ? kho.TinNhan[kho.TinNhan.Count - 1].MaTinNhan : 0;

                if (danhDauDaDoc && maMoiNhat > maDaDocTruoc)
                {
                    kho.DaDocDenMa[maTaiKhoan] = maMoiNhat;
                    LuuKho(kho);
                    soChuaDoc = 0;
                }
                else
                {
                    var moc = maDaDocTruoc;
                    soChuaDoc = kho.TinNhan.Count(t => t.MaTinNhan > moc && t.MaNguoiGui != maTaiKhoan);
                }

                return kho.TinNhan.ToList();
            }
        }

        public int DemChuaDoc(int maTaiKhoan)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                var moc = kho.DaDocDenMa.ContainsKey(maTaiKhoan) ? kho.DaDocDenMa[maTaiKhoan] : 0;
                return kho.TinNhan.Count(t => t.MaTinNhan > moc && t.MaNguoiGui != maTaiKhoan);
            }
        }

        public void DanhDauDaDoc(int maTaiKhoan)
        {
            lock (Khoa)
            {
                var kho = DocKho();
                var maMoiNhat = kho.TinNhan.Count > 0 ? kho.TinNhan[kho.TinNhan.Count - 1].MaTinNhan : 0;
                if (!kho.DaDocDenMa.ContainsKey(maTaiKhoan) || kho.DaDocDenMa[maTaiKhoan] < maMoiNhat)
                {
                    kho.DaDocDenMa[maTaiKhoan] = maMoiNhat;
                    LuuKho(kho);
                }
            }
        }

        public TinNhanNoiBo GuiTin(TaiKhoan nguoiGui, string noiDung, IReadOnlyList<TaiKhoan> thanhVien)
        {
            var sach = (noiDung ?? "").Trim();
            if (sach.Length == 0)
                throw new InvalidOperationException("Vui lòng nhập nội dung tin nhắn.");
            if (sach.Length > 1000)
                sach = sach.Substring(0, 1000);

            var maTag = new HashSet<int>();
            var tenTag = new List<string>();
            var ds = thanhVien ?? new TaiKhoan[0];

            // Phân tích @tatca / @all hoặc @TenDangNhap trong nội dung tin nhắn
            var khop = Regex.Matches(sach, @"@([A-Za-z0-9_.\-]+)");
            foreach (Match m in khop)
            {
                var khoa = m.Groups[1].Value;
                if (string.Equals(khoa, "tatca", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(khoa, "all", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var tv in ds.Where(x => x.MaTaiKhoan != nguoiGui.MaTaiKhoan))
                    {
                        if (maTag.Add(tv.MaTaiKhoan))
                            tenTag.Add(tv.HoTen);
                    }
                    continue;
                }

                var tim = ds.FirstOrDefault(x =>
                    string.Equals(x.TenDangNhap, khoa, StringComparison.OrdinalIgnoreCase));
                if (tim != null && tim.MaTaiKhoan != nguoiGui.MaTaiKhoan && maTag.Add(tim.MaTaiKhoan))
                {
                    tenTag.Add(tim.HoTen);
                }
            }

            lock (Khoa)
            {
                var kho = DocKho();
                var tin = new TinNhanNoiBo
                {
                    MaTinNhan = kho.MaTinNhanTiepTheo++,
                    MaNguoiGui = nguoiGui.MaTaiKhoan,
                    TenDangNhapGui = nguoiGui.TenDangNhap,
                    TenNguoiGui = nguoiGui.HoTen,
                    VaiTroGui = nguoiGui.Quyen == QuyenTaiKhoan.Admin ? "Admin" : "NhanVien",
                    NoiDung = sach,
                    MaNguoiDuocTag = maTag.ToList(),
                    TenNguoiDuocTag = tenTag,
                    ThoiGian = DateTime.Now
                };

                kho.TinNhan.Add(tin);
                if (kho.TinNhan.Count > ToiDaTinLuu)
                    kho.TinNhan.RemoveRange(0, kho.TinNhan.Count - ToiDaTinLuu);

                kho.DaDocDenMa[nguoiGui.MaTaiKhoan] = tin.MaTinNhan;
                LuuKho(kho);
                return tin;
            }
        }
    }
}
