using System.Collections.Generic;

namespace Nhom9_QuanLyVanPhongPham.Models
{
    public static class TrangThaiDonHang
    {
        public const string ChoXacNhan = "ChoXacNhan";
        public const string DaXacNhan = "DaXacNhan";
        public const string DangGiao = "DangGiao";
        public const string HoanThanh = "HoanThanh";
        public const string DaHuy = "DaHuy";

        public static IReadOnlyDictionary<string, string> Ten { get; } = new Dictionary<string, string>
        {
            { ChoXacNhan, "Chờ xác nhận" },
            { DaXacNhan, "Đã xác nhận" },
            { DangGiao, "Đang giao" },
            { HoanThanh, "Hoàn thành" },
            { DaHuy, "Đã hủy" }
        };

        public static string HienThi(string trangThai)
        {
            return trangThai != null && Ten.TryGetValue(trangThai, out var ten) ? ten : trangThai;
        }

        public static IReadOnlyList<string> TiepTheo(string trangThai)
        {
            switch (trangThai)
            {
                case ChoXacNhan: return new[] { DangGiao, DaHuy };
                case DaXacNhan: return new[] { DangGiao, DaHuy };
                case DangGiao: return new[] { HoanThanh, DaHuy };
                default: return new string[0];
            }
        }
    }
}
