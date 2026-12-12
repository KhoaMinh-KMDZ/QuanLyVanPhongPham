using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Hosting;
using Newtonsoft.Json;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class PhanHoiDanhGiaItem
    {
        public int MaSanPham { get; set; }
        public int MaTacGia { get; set; }
        public string TenShop { get; set; }
        public string NoiDung { get; set; }
        public DateTime CapNhatLuc { get; set; }
    }

    public class PhanHoiDanhGiaService
    {
        public const string TenShopMacDinh = "Góc Văn Phòng";
        private static readonly object Khoa = new object();

        private static string DuongDanTep()
        {
            var thuMuc = HostingEnvironment.MapPath("~/App_Data/PhanHoiDanhGia")
                ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "PhanHoiDanhGia");
            if (!Directory.Exists(thuMuc))
                Directory.CreateDirectory(thuMuc);
            return Path.Combine(thuMuc, "phan-hoi.json");
        }

        private static List<PhanHoiDanhGiaItem> DocTatCa()
        {
            var duongDan = DuongDanTep();
            if (!File.Exists(duongDan))
                return new List<PhanHoiDanhGiaItem>();
            try
            {
                return JsonConvert.DeserializeObject<List<PhanHoiDanhGiaItem>>(File.ReadAllText(duongDan))
                    ?? new List<PhanHoiDanhGiaItem>();
            }
            catch
            {
                return new List<PhanHoiDanhGiaItem>();
            }
        }

        private static void LuuTatCa(List<PhanHoiDanhGiaItem> danhSach)
        {
            var duongDan = DuongDanTep();
            var tam = duongDan + ".tmp";
            File.WriteAllText(tam, JsonConvert.SerializeObject(danhSach, Formatting.Indented));
            if (File.Exists(duongDan))
                File.Replace(tam, duongDan, null);
            else
                File.Move(tam, duongDan);
        }

        public Dictionary<int, PhanHoiDanhGiaItem> DocTheoSanPham(int maSanPham)
        {
            lock (Khoa)
            {
                return DocTatCa()
                    .Where(x => x.MaSanPham == maSanPham)
                    .GroupBy(x => x.MaTacGia)
                    .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CapNhatLuc).First());
            }
        }

        public void LuuPhanHoi(int maSanPham, int maTacGia, string noiDung)
        {
            var text = (noiDung ?? "").Trim();
            if (text.Length == 0 || text.Length > 500)
                throw new InvalidOperationException("Nội dung phản hồi cần từ 1 đến 500 ký tự.");

            lock (Khoa)
            {
                var ds = DocTatCa();
                var cu = ds.FirstOrDefault(x => x.MaSanPham == maSanPham && x.MaTacGia == maTacGia);
                if (cu == null)
                {
                    ds.Add(new PhanHoiDanhGiaItem
                    {
                        MaSanPham = maSanPham,
                        MaTacGia = maTacGia,
                        TenShop = TenShopMacDinh,
                        NoiDung = text,
                        CapNhatLuc = DateTime.Now
                    });
                }
                else
                {
                    cu.TenShop = TenShopMacDinh;
                    cu.NoiDung = text;
                    cu.CapNhatLuc = DateTime.Now;
                }
                LuuTatCa(ds);
            }
        }

        public void XoaPhanHoi(int maSanPham, int maTacGia)
        {
            lock (Khoa)
            {
                var ds = DocTatCa();
                var soXoa = ds.RemoveAll(x => x.MaSanPham == maSanPham && x.MaTacGia == maTacGia);
                if (soXoa > 0)
                    LuuTatCa(ds);
            }
        }
    }
}
