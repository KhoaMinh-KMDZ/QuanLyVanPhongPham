using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Mvc;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    internal static class TepCsv
    {
        public static FileContentResult Tao(string ten, string[] tieuDe, IEnumerable<object[]> dong)
        {
            // Dùng UTF-16 LE (có BOM) + phân tách Tab (\t) để Excel tự chia cột chuẩn trên cả máy vi-VN và en-US
            var csv = new StringBuilder();
            csv.Append(string.Join("\t", tieuDe.Select(Thoat))).Append("\r\n");
            foreach (var row in dong)
                csv.Append(string.Join("\t", row.Select(Thoat))).Append("\r\n");

            var utf16 = new UnicodeEncoding(false, true);
            var bytes = utf16.GetPreamble().Concat(utf16.GetBytes(csv.ToString())).ToArray();
            return new FileContentResult(bytes, "text/csv; charset=utf-16le") { FileDownloadName = ten };
        }

        private static string Thoat(object giaTri)
        {
            if (giaTri == null)
                return "";

            if (giaTri is decimal soThapPhan)
                return soThapPhan.ToString("0.##", CultureInfo.InvariantCulture);
            if (giaTri is int || giaTri is long || giaTri is short || giaTri is byte || giaTri is double || giaTri is float)
                return Convert.ToString(giaTri, CultureInfo.InvariantCulture);

            var chuoi = Convert.ToString(giaTri, CultureInfo.InvariantCulture) ?? "";
            if (giaTri is string && "=+-@".IndexOf(chuoi.TrimStart().FirstOrDefault()) >= 0)
                chuoi = "'" + chuoi;

            if (chuoi.IndexOfAny(new[] { '\t', '"', '\r', '\n' }) >= 0)
                return "\"" + chuoi.Replace("\"", "\"\"") + "\"";
            return chuoi;
        }
    }
}
