using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Hosting;
using Newtonsoft.Json;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class CauHinhDanhMucItem
    {
        public string Icon { get; set; }
        public bool DaAn { get; set; }
    }

    public class BieuTuongDanhMucMau
    {
        public string Lop { get; set; }
        public string Ten { get; set; }
    }

    public static class CauHinhDanhMucService
    {
        private static readonly object Khoa = new object();

        public static readonly IReadOnlyList<BieuTuongDanhMucMau> DanhSachIcon = new[]
        {
            new BieuTuongDanhMucMau { Lop = "bi-pen", Ten = "Bút viết" },
            new BieuTuongDanhMucMau { Lop = "bi-pencil", Ten = "Bút chì" },
            new BieuTuongDanhMucMau { Lop = "bi-journal-bookmark", Ten = "Vở & Sổ" },
            new BieuTuongDanhMucMau { Lop = "bi-book", Ten = "Sách vở" },
            new BieuTuongDanhMucMau { Lop = "bi-file-earmark-text", Ten = "Giấy in" },
            new BieuTuongDanhMucMau { Lop = "bi-sticky", Ten = "Giấy note" },
            new BieuTuongDanhMucMau { Lop = "bi-folder2-open", Ten = "Lưu trữ" },
            new BieuTuongDanhMucMau { Lop = "bi-briefcase", Ten = "Hồ sơ" },
            new BieuTuongDanhMucMau { Lop = "bi-scissors", Ten = "Kéo & Cắt" },
            new BieuTuongDanhMucMau { Lop = "bi-paperclip", Ten = "Kẹp & Ghim" },
            new BieuTuongDanhMucMau { Lop = "bi-rulers", Ten = "Thước kẻ" },
            new BieuTuongDanhMucMau { Lop = "bi-palette", Ten = "Mỹ thuật" },
            new BieuTuongDanhMucMau { Lop = "bi-brush", Ten = "Bút màu" },
            new BieuTuongDanhMucMau { Lop = "bi-easel", Ten = "Bảng viết" },
            new BieuTuongDanhMucMau { Lop = "bi-calculator", Ten = "Máy tính" },
            new BieuTuongDanhMucMau { Lop = "bi-box-seam", Ten = "Văn phòng" },
            new BieuTuongDanhMucMau { Lop = "bi-tag", Ten = "Khuyến mãi" },
            new BieuTuongDanhMucMau { Lop = "bi-grid", Ten = "Khác" }
        };

        private static readonly HashSet<string> TapIconHopLe =
            new HashSet<string>(DanhSachIcon.Select(x => x.Lop), StringComparer.OrdinalIgnoreCase);

        private static string DuongDanTep()
        {
            var thuMuc = HostingEnvironment.MapPath("~/App_Data/DanhMuc")
                ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "DanhMuc");
            Directory.CreateDirectory(thuMuc);
            return Path.Combine(thuMuc, "cau-hinh-danh-muc.json");
        }

        public static Dictionary<int, CauHinhDanhMucItem> LayTatCa()
        {
            lock (Khoa)
            {
                return DocNoiBo();
            }
        }

        public static CauHinhDanhMucItem LayTheoMa(int maLoai)
        {
            lock (Khoa)
            {
                var duLieu = DocNoiBo();
                return duLieu.TryGetValue(maLoai, out var item) && item != null
                    ? new CauHinhDanhMucItem { Icon = item.Icon, DaAn = item.DaAn }
                    : new CauHinhDanhMucItem();
            }
        }

        public static void Luu(int maLoai, string icon, bool daAn)
        {
            var iconSach = !string.IsNullOrWhiteSpace(icon) && TapIconHopLe.Contains(icon.Trim())
                ? icon.Trim()
                : null;
            lock (Khoa)
            {
                var duLieu = DocNoiBo();
                if (iconSach == null && !daAn)
                    duLieu.Remove(maLoai);
                else
                    duLieu[maLoai] = new CauHinhDanhMucItem { Icon = iconSach, DaAn = daAn };
                GhiNoiBo(duLieu);
            }
        }

        public static void Xoa(int maLoai)
        {
            lock (Khoa)
            {
                var duLieu = DocNoiBo();
                if (duLieu.Remove(maLoai))
                    GhiNoiBo(duLieu);
            }
        }

        public static string LayIcon(int maLoai, string tenLoai, IDictionary<int, CauHinhDanhMucItem> banDo = null)
        {
            var nguon = banDo ?? LayTatCa();
            if (nguon != null && nguon.TryGetValue(maLoai, out var item)
                && item != null && !string.IsNullOrWhiteSpace(item.Icon)
                && TapIconHopLe.Contains(item.Icon))
            {
                return item.Icon;
            }
            return IconMacDinh(tenLoai);
        }

        public static string IconMacDinh(string tenLoai)
        {
            var t = (tenLoai ?? "").ToLowerInvariant();
            if (t.Contains("bút chì")) return "bi-pencil";
            if (t.Contains("bút")) return "bi-pen";
            if (t.Contains("vở") || t.Contains("sổ")) return "bi-journal-bookmark";
            if (t.Contains("note") || t.Contains("ghi chú")) return "bi-sticky";
            if (t.Contains("giấy")) return "bi-file-earmark-text";
            if (t.Contains("học sinh") || t.Contains("mỹ thuật")) return "bi-palette";
            if (t.Contains("văn phòng") || t.Contains("dụng cụ") || t.Contains("kéo")) return "bi-scissors";
            if (t.Contains("hồ sơ") || t.Contains("lưu trữ") || t.Contains("bìa")) return "bi-folder2-open";
            if (t.Contains("keo") || t.Contains("dán") || t.Contains("kẹp") || t.Contains("ghim")) return "bi-paperclip";
            if (t.Contains("bảng") || t.Contains("trường")) return "bi-easel";
            return "bi-grid";
        }

        public static List<LoaiSanPham> LocDanhMucHienThi(IList<LoaiSanPham> tatCa)
        {
            if (tatCa == null || tatCa.Count == 0)
                return new List<LoaiSanPham>();

            var banDo = LayTatCa();
            if (banDo.Count == 0)
                return tatCa.ToList();

            var maBiAn = new HashSet<int>(banDo.Where(kv => kv.Value != null && kv.Value.DaAn).Select(kv => kv.Key));
            if (maBiAn.Count == 0)
                return tatCa.ToList();

            return tatCa.Where(loai =>
                !maBiAn.Contains(loai.MaLoai)
                && (!loai.MaLoaiCha.HasValue || !maBiAn.Contains(loai.MaLoaiCha.Value))
            ).ToList();
        }

        private static Dictionary<int, CauHinhDanhMucItem> DocNoiBo()
        {
            var tep = DuongDanTep();
            if (!File.Exists(tep))
                return new Dictionary<int, CauHinhDanhMucItem>();
            try
            {
                var json = File.ReadAllText(tep, Encoding.UTF8);
                return JsonConvert.DeserializeObject<Dictionary<int, CauHinhDanhMucItem>>(json)
                    ?? new Dictionary<int, CauHinhDanhMucItem>();
            }
            catch
            {
                return new Dictionary<int, CauHinhDanhMucItem>();
            }
        }

        private static void GhiNoiBo(Dictionary<int, CauHinhDanhMucItem> duLieu)
        {
            var tep = DuongDanTep();
            var tepTam = tep + ".tmp";
            File.WriteAllText(tepTam, JsonConvert.SerializeObject(duLieu, Formatting.Indented), Encoding.UTF8);
            if (File.Exists(tep))
                File.Replace(tepTam, tep, null);
            else
                File.Move(tepTam, tep);
        }
    }
}
