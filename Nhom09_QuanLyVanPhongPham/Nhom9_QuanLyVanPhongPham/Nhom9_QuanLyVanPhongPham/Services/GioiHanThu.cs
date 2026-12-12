using System;
using System.Linq;
using System.Web;
using System.Web.Caching;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    internal static class GioiHanThu
    {
        private static readonly object[] Khoa = Enumerable.Range(0, 64).Select(_ => new object()).ToArray();

        private sealed class BoDem
        {
            public int SoLan { get; set; }
            public DateTime HetHan { get; set; }
        }

        public static object DongBo(string khoa) => Khoa[(khoa.GetHashCode() & int.MaxValue) % Khoa.Length];
        public static bool DaHetLuot(string khoa, int gioiHan) => (HttpRuntime.Cache[khoa] as BoDem)?.SoLan >= gioiHan;
        public static void Xoa(string khoa) => HttpRuntime.Cache.Remove(khoa);

        public static void Ghi(string khoa, int gioiHan, int phutDem, int? phutKhoa = null)
        {
            var cu = HttpRuntime.Cache[khoa] as BoDem;
            var soLan = (cu?.SoLan ?? 0) + 1;
            var now = DateTime.UtcNow;
            var hetHan = phutKhoa.HasValue && soLan >= gioiHan
                ? now.AddMinutes(phutKhoa.Value)
                : cu?.HetHan ?? now.AddMinutes(phutDem);
            HttpRuntime.Cache.Insert(khoa, new BoDem { SoLan = soLan, HetHan = hetHan },
                null, hetHan, Cache.NoSlidingExpiration);
        }

        public static bool Thu(string khoa, int gioiHan)
        {
            lock (DongBo(khoa))
            {
                if (DaHetLuot(khoa, gioiHan)) return false;
                Ghi(khoa, gioiHan, 15);
                return true;
            }
        }
    }
}
