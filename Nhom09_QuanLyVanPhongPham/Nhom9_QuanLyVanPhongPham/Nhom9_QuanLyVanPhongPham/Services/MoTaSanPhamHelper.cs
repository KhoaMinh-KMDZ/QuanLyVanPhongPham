using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public class MoTaDayDuSanPham
    {
        public IReadOnlyList<string> MoTaNgan { get; set; }
        public string GioiThieu { get; set; }
        public IReadOnlyList<string> DacDiemNoiBat { get; set; }
        public IReadOnlyList<KeyValuePair<string, string>> ThongSo { get; set; }
        public IReadOnlyList<string> HuongDanBaoQuan { get; set; }
    }

    public static class MoTaSanPhamHelper
    {
        public static bool LaAnhPlaceholder(string duongDan)
        {
            return string.IsNullOrWhiteSpace(duongDan)
                || duongDan.IndexOf("van-phong-pham.svg", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool LaMoTaDemo(string moTa)
        {
            if (string.IsNullOrWhiteSpace(moTa)) return true;
            var t = moTa.Trim();
            return t.StartsWith("Sản phẩm demo", StringComparison.OrdinalIgnoreCase)
                || t.Equals("Chọn quy cách khi mua.", StringComparison.OrdinalIgnoreCase);
        }

        public static string AnhDaiDienTheoLoai(string tenLoai)
        {
            var t = (tenLoai ?? "").ToLowerInvariant();
            if (t.Contains("bút") || t.Contains("viết")) return "~/Content/Images/cua-hang/but-viet.jpg";
            if (t.Contains("sổ") || t.Contains("vở") || t.Contains("tập")) return "~/Content/Images/cua-hang/so-tay.jpg";
            if (t.Contains("giấy") || t.Contains("bìa") || t.Contains("lưu trữ")) return "~/Content/Images/cua-hang/ban-lam-viec.jpg";
            return "~/Content/Images/cua-hang/dung-cu.jpg";
        }

        public static IReadOnlyList<KeyValuePair<string, string>> TaoBoAnhHienThi(SanPham sp, IReadOnlyList<HinhAnhSanPham> hinhTrongDb, string tenLoai)
        {
            var ketQua = new List<KeyValuePair<string, string>>();
            var daCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (hinhTrongDb != null)
            {
                foreach (var h in hinhTrongDb)
                {
                    if (!LaAnhPlaceholder(h.DuongDan) && daCo.Add(h.DuongDan))
                    {
                        ketQua.Add(new KeyValuePair<string, string>(h.DuongDan, string.IsNullOrWhiteSpace(h.ChuThich) ? sp.TenSanPham : h.ChuThich));
                    }
                }
            }

            if (ketQua.Count == 0)
            {
                var anhChinh = !LaAnhPlaceholder(sp.HinhAnh) ? sp.HinhAnh : AnhDaiDienTheoLoai(tenLoai);
                ketQua.Add(new KeyValuePair<string, string>(anhChinh, sp.TenSanPham));
            }

            return ketQua;
        }

        public static string ChuanHoaTenPhanLoai(string tenSanPham, string tenTuyChon)
        {
            if (string.IsNullOrWhiteSpace(tenTuyChon)) return "";
            var goc = tenTuyChon.Trim();
            var lower = goc.ToLowerInvariant();
            var spLower = (tenSanPham ?? "").ToLowerInvariant();

            // Helper tách màu cuối để hiển thị rõ ràng, dễ hiểu
            string[] cacMau =
            {
                "xanh navy", "xanh dương", "xanh ngọc", "xanh rêu", "xanh lá", "xanh",
                "trắng mờ", "trắng bóng", "trắng", "trong suốt", "trong",
                "đỏ", "đen", "xám", "hồng", "vàng", "tím", "cam", "kem", "nâu", "kraft", "neon", "pastel", "lạnh"
            };

            Func<string, string> vietHoaDau = s =>
            {
                if (string.IsNullOrEmpty(s)) return s;
                return char.ToUpper(s[0]) + s.Substring(1);
            };

            Func<string, string> chuanTenMau = m =>
            {
                switch (m)
                {
                    case "trong": return "Trong suốt";
                    case "lạnh": return "Tông màu lạnh";
                    case "kraft": return "Giấy Kraft";
                    default: return vietHoaDau(m);
                }
            };

            // 1. Nhóm giấy ghi việc / planner (sửa các tên ngắn dễ gây khó hiểu như "Việc hôm nay xanh", "Ưu tiên tím", "Lịch tuần hồng")
            if (lower.StartsWith("việc hôm nay "))
                return "Mẫu Kế hoạch ngày · " + chuanTenMau(lower.Substring("việc hôm nay ".Length).Trim());
            if (lower.StartsWith("ưu tiên "))
                return "Mẫu Việc ưu tiên · " + chuanTenMau(lower.Substring("ưu tiên ".Length).Trim());
            if (lower.StartsWith("lịch tuần "))
                return "Mẫu Lịch tuần · " + chuanTenMau(lower.Substring("lịch tuần ".Length).Trim());
            if (lower.StartsWith("tuần ") || lower.StartsWith("tháng "))
            {
                var phan = goc.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (phan.Length >= 3)
                {
                    var loaiLich = lower.StartsWith("tuần ") ? "Lịch tuần " : "Lịch tháng ";
                    var kho = phan[1].ToUpperInvariant();
                    var mau = string.Join(" ", phan.Skip(2)).ToLowerInvariant();
                    return loaiLich + kho + " · " + chuanTenMau(mau);
                }
            }

            // 2. Nhóm khay hồ sơ đơn / đôi / ba tầng
            if (lower.Contains(" ba tầng "))
            {
                var idx = lower.IndexOf(" ba tầng ", StringComparison.Ordinal);
                return "Khay " + goc.Substring(0, idx).Trim() + " 3 tầng · " + chuanTenMau(lower.Substring(idx + 9).Trim());
            }
            if (lower.Contains(" đôi "))
            {
                var idx = lower.IndexOf(" đôi ", StringComparison.Ordinal);
                return "Khay " + goc.Substring(0, idx).Trim() + " 2 tầng · " + chuanTenMau(lower.Substring(idx + 5).Trim());
            }
            if (lower.Contains(" đơn "))
            {
                var idx = lower.IndexOf(" đơn ", StringComparison.Ordinal);
                return "Khay " + goc.Substring(0, idx).Trim() + " 1 tầng · " + chuanTenMau(lower.Substring(idx + 5).Trim());
            }

            // 3. Nhóm bấm kim
            if (spLower.Contains("bấm kim"))
            {
                foreach (var mau in cacMau)
                {
                    if (lower.EndsWith(" " + mau))
                    {
                        var co = goc.Substring(0, goc.Length - mau.Length).Trim();
                        return "Cỡ kim " + co + " · " + chuanTenMau(mau);
                    }
                }
            }

            // 4. Nhóm bút / ruột bút có cỡ ngòi (0,5 mm xanh -> Ngòi 0,5 mm · Xanh)
            if (System.Text.RegularExpressions.Regex.IsMatch(lower, @"^\d+[.,]\d+\s*mm\s+"))
            {
                var m = System.Text.RegularExpressions.Regex.Match(goc, @"^(\d+[.,]\d+\s*mm)\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    var phanSau = m.Groups[2].Value.Trim();
                    var laDoCung = phanSau.Equals("HB", StringComparison.OrdinalIgnoreCase)
                        || phanSau.Equals("2B", StringComparison.OrdinalIgnoreCase)
                        || phanSau.Equals("B", StringComparison.OrdinalIgnoreCase);
                    return "Ngòi " + m.Groups[1].Value + " · " + (laDoCung ? "Độ cứng " + phanSau.ToUpperInvariant() : chuanTenMau(phanSau.ToLowerInvariant()));
                }
            }

            // 5. Nhóm đầu tròn / đầu vát
            if (lower.StartsWith("đầu tròn ") || lower.StartsWith("đầu vát "))
            {
                var kieu = lower.StartsWith("đầu tròn ") ? "Đầu tròn" : "Đầu vát";
                var mau = lower.Substring(kieu.Length).Trim();
                return kieu + " · Mực " + mau;
            }

            // 6. Nhóm bộ màu giấy đánh dấu (4 màu trong -> Bộ 4 màu · Trong suốt)
            var mMau = System.Text.RegularExpressions.Regex.Match(goc, @"^(\d+)\s+màu\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mMau.Success)
                return "Bộ " + mMau.Groups[1].Value + " màu · " + chuanTenMau(mMau.Groups[2].Value.Trim().ToLowerInvariant());

            // 7. Nhóm hộp bút / túi bút (Vải đen, Nhựa trong xanh, Hai ngăn đen)
            if (lower.StartsWith("vải "))
                return "Chất liệu vải · " + chuanTenMau(lower.Substring(4).Trim());
            if (lower.StartsWith("nhựa trong "))
                return "Nhựa trong · " + chuanTenMau(lower.Substring("nhựa trong ".Length).Trim());
            if (lower.StartsWith("hai ngăn "))
                return "Loại 2 ngăn · " + chuanTenMau(lower.Substring("hai ngăn ".Length).Trim());

            // 8. Nhóm tẩy chì (Nhỏ trắng, Vừa đen, Lớn xanh)
            if (lower.StartsWith("nhỏ ") || lower.StartsWith("vừa ") || lower.StartsWith("lớn "))
            {
                var space = goc.IndexOf(' ');
                return "Cỡ " + goc.Substring(0, space).ToLowerInvariant() + " · " + chuanTenMau(lower.Substring(space + 1).Trim());
            }

            // 9. Nhóm giấy decal (Trắng mờ 10 tờ, Trong 25 tờ, Kraft 10 tờ)
            var mDecal = System.Text.RegularExpressions.Regex.Match(goc, @"^(trắng mờ|trắng bóng|trong|kraft)\s+(\d+\s*tờ)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mDecal.Success)
                return chuanTenMau(mDecal.Groups[1].Value.ToLowerInvariant()) + " · " + mDecal.Groups[2].Value;

            // 10. Nhóm bìa còng (A4 3 cm đen -> Khổ A4 · Gáy 3 cm · Đen)
            var mCong = System.Text.RegularExpressions.Regex.Match(goc, @"^(A\d|B\d)\s+(\d+\s*cm)\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mCong.Success)
                return "Khổ " + mCong.Groups[1].Value.ToUpperInvariant() + " · Gáy " + mCong.Groups[2].Value + " · " + chuanTenMau(mCong.Groups[3].Value.Trim().ToLowerInvariant());

            // 11. Nhóm giấy màu / giấy in (A4 hồng 50 tờ, A4 70 gsm 500 tờ)
            var mGiayGsm = System.Text.RegularExpressions.Regex.Match(goc, @"^(A\d|B\d)\s+(\d+\s*gsm)\s+(\d+\s*tờ)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mGiayGsm.Success)
                return "Khổ " + mGiayGsm.Groups[1].Value.ToUpperInvariant() + " · " + mGiayGsm.Groups[2].Value + " (" + mGiayGsm.Groups[3].Value + ")";

            var mGiayMau = System.Text.RegularExpressions.Regex.Match(goc, @"^(A\d|B\d)\s+([^\d]+?)\s+(\d+\s*tờ)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mGiayMau.Success)
                return "Khổ " + mGiayMau.Groups[1].Value.ToUpperInvariant() + " · " + chuanTenMau(mGiayMau.Groups[2].Value.Trim().ToLowerInvariant()) + " (" + mGiayMau.Groups[3].Value + ")";

            // 12. Nhóm vở / sổ (48 trang xanh, A5 120 trang)
            var mTrangMau = System.Text.RegularExpressions.Regex.Match(goc, @"^(\d+\s*trang)\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mTrangMau.Success)
                return mTrangMau.Groups[1].Value + " · Bìa " + mTrangMau.Groups[2].Value.Trim().ToLowerInvariant();

            var mKhoTrang = System.Text.RegularExpressions.Regex.Match(goc, @"^(A\d|B\d)\s+(\d+\s*trang)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mKhoTrang.Success)
                return "Khổ " + mKhoTrang.Groups[1].Value.ToUpperInvariant() + " · " + mKhoTrang.Groups[2].Value;

            // 13. Nhóm kéo / thước / giấy note có kích thước + màu (13 cm đen, 76×76 mm trong)
            var mKtMau = System.Text.RegularExpressions.Regex.Match(goc, @"^([\d×x.,]+\s*(?:cm|mm))\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mKtMau.Success)
            {
                var tienTo = (spLower.Contains("kéo") || spLower.Contains("thước")) ? "Dài " : "Cỡ ";
                return tienTo + mKtMau.Groups[1].Value + " · " + chuanTenMau(mKtMau.Groups[2].Value.Trim().ToLowerInvariant());
            }

            // 14. Nhóm khổ giấy + màu (A5 trong, A4 xanh, A6 kem)
            var mKhoMau = System.Text.RegularExpressions.Regex.Match(goc, @"^(A\d|B\d)\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mKhoMau.Success)
            {
                var sau = mKhoMau.Groups[2].Value.Trim();
                if (!sau.Contains("nhẫn") && !sau.Contains("gsm") && !sau.Contains("phối"))
                    return "Khổ " + mKhoMau.Groups[1].Value.ToUpperInvariant() + " · " + chuanTenMau(sau.ToLowerInvariant());
            }

            // 15. Bút chì độ cứng đơn (2H, HB, 2B...)
            if (spLower.Contains("bút chì") && System.Text.RegularExpressions.Regex.IsMatch(goc, @"^(\d?[HB]|F)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                return "Độ cứng " + goc.ToUpperInvariant();

            return vietHoaDau(goc);
        }

        public static string LayMaMauTuyChon(string tenTuyChon, int viTri = 0)
        {
            var t = (tenTuyChon ?? "").ToLowerInvariant();
            if (t.Contains("đen")) return "#1e293b";
            if (t.Contains("xám") || t.Contains("ghi")) return "#64748b";
            if (t.Contains("xanh lá") || t.Contains("lục")) return "#15803d";
            if (t.Contains("xanh ngọc") || t.Contains("mint")) return "#0d9488";
            if (t.Contains("xanh")) return "#2563eb";
            if (t.Contains("hồng")) return "#db2777";
            if (t.Contains("đỏ")) return "#dc2626";
            if (t.Contains("cam")) return "#ea580c";
            if (t.Contains("vàng")) return "#ca8a04";
            if (t.Contains("tím")) return "#7c3aed";
            if (t.Contains("nâu") || t.Contains("kraft")) return "#92400e";
            if (t.Contains("trắng") || t.Contains("trong")) return "#cbd5e1";
            if (t.Contains("kem") || t.Contains("be")) return "#d6c3a5";
            if (t.Contains("bạc")) return "#94a3b8";

            var bangMau = new[] { "#102c46", "#2563eb", "#ef7b45", "#15803d", "#7c3aed", "#0d9488", "#be123c", "#64748b" };
            return bangMau[Math.Abs(viTri) % bangMau.Length];
        }

        public static string TaoAnhBienTheSvg(string tenSanPham, string tenTuyChon, string tenLoai, string donViTinh, int viTri)
        {
            var mauChinh = LayMaMauTuyChon(tenTuyChon, viTri);
            var mauNen = mauChinh == "#cbd5e1" ? "#f1f5f9" : "#f7f5ef";
            var tenSp = ThoatXml(CatChuoi(tenSanPham ?? "Văn phòng phẩm", 34));
            var nhanTc = ThoatXml(CatChuoi(tenTuyChon ?? "Tiêu chuẩn", 26));
            var nhanLoai = ThoatXml(CatChuoi(tenLoai ?? "Văn phòng phẩm", 28));
            var dvt = ThoatXml(donViTinh ?? "Cái");
            var loaiThap = ((tenLoai ?? "") + " " + (tenSanPham ?? "")).ToLowerInvariant();

            string hinhMinhHoa;
            if (loaiThap.Contains("bút") || loaiThap.Contains("viết"))
            {
                hinhMinhHoa =
                    "<g transform='translate(200,130) rotate(-32)'>" +
                    "<rect x='-18' y='-95' width='36' height='165' rx='10' fill='" + mauChinh + "'/>" +
                    "<rect x='-18' y='-38' width='36' height='12' fill='#ffffff' opacity='0.35'/>" +
                    "<polygon points='-18,70 18,70 0,112' fill='#e2e8f0'/>" +
                    "<polygon points='-6,98 6,98 0,112' fill='" + mauChinh + "'/>" +
                    "<rect x='14' y='-78' width='7' height='62' rx='3' fill='#f8fafc' opacity='0.85'/>" +
                    "</g>";
            }
            else if (loaiThap.Contains("bấm kim") || loaiThap.Contains("kẹp") || loaiThap.Contains("ghim"))
            {
                hinhMinhHoa =
                    "<g transform='translate(200,155)'>" +
                    "<rect x='-95' y='24' width='190' height='26' rx='10' fill='#cbd5e1'/>" +
                    "<path d='M-92,24 L-72,-36 Q-64,-56 -40,-56 L78,-56 Q96,-56 96,-36 L96,4 Q96,18 80,18 L-65,18 Z' fill='" + mauChinh + "'/>" +
                    "<rect x='-56' y='-42' width='120' height='12' rx='6' fill='#ffffff' opacity='0.28'/>" +
                    "<rect x='-86' y='16' width='172' height='10' rx='4' fill='#475569'/>" +
                    "</g>";
            }
            else if (loaiThap.Contains("sổ") || loaiThap.Contains("vở") || loaiThap.Contains("giấy") || loaiThap.Contains("bìa"))
            {
                hinhMinhHoa =
                    "<g transform='translate(200,145)'>" +
                    "<rect x='-76' y='-94' width='152' height='188' rx='14' fill='" + mauChinh + "'/>" +
                    "<rect x='-76' y='-94' width='22' height='188' rx='6' fill='#0f172a' opacity='0.22'/>" +
                    "<rect x='-36' y='-56' width='90' height='46' rx='6' fill='#ffffff' opacity='0.92'/>" +
                    "<line x1='-24' y1='-38' x2='40' y2='-38' stroke='" + mauChinh + "' stroke-width='4' stroke-linecap='round'/>" +
                    "<line x1='-24' y1='-24' x2='24' y2='-24' stroke='#94a3b8' stroke-width='3' stroke-linecap='round'/>" +
                    "<rect x='46' y='-94' width='10' height='188' fill='#ef7b45' opacity='0.85'/>" +
                    "</g>";
            }
            else
            {
                hinhMinhHoa =
                    "<g transform='translate(200,145)'>" +
                    "<circle cx='0' cy='0' r='86' fill='" + mauChinh + "' opacity='0.14'/>" +
                    "<rect x='-64' y='-64' width='128' height='128' rx='24' fill='" + mauChinh + "'/>" +
                    "<rect x='-38' y='-30' width='76' height='14' rx='7' fill='#ffffff' opacity='0.9'/>" +
                    "<rect x='-38' y='-4' width='56' height='10' rx='5' fill='#ffffff' opacity='0.65'/>" +
                    "<rect x='-38' y='18' width='42' height='10' rx='5' fill='#ffffff' opacity='0.5'/>" +
                    "</g>";
            }

            var svg =
                "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 400 400'>" +
                "<rect width='400' height='400' fill='" + mauNen + "'/>" +
                "<circle cx='330' cy='70' r='90' fill='" + mauChinh + "' opacity='0.08'/>" +
                "<circle cx='65' cy='325' r='70' fill='" + mauChinh + "' opacity='0.08'/>" +
                "<rect x='24' y='24' width='180' height='28' rx='14' fill='#ffffff' stroke='#e2e8f0'/>" +
                "<circle cx='40' cy='38' r='6' fill='" + mauChinh + "'/>" +
                "<text x='54' y='42' font-family='Segoe UI,Arial,sans-serif' font-size='11' font-weight='700' fill='#334155'>" + nhanLoai + "</text>" +
                hinhMinhHoa +
                "<rect x='36' y='290' width='328' height='82' rx='14' fill='#ffffff' stroke='#e2e8f0'/>" +
                "<circle cx='62' cy='320' r='11' fill='" + mauChinh + "' stroke='#e2e8f0' stroke-width='2'/>" +
                "<text x='84' y='324' font-family='Segoe UI,Arial,sans-serif' font-size='16' font-weight='700' fill='#102c46'>" + nhanTc + "</text>" +
                "<text x='52' y='352' font-family='Segoe UI,Arial,sans-serif' font-size='12' fill='#64748b'>" + tenSp + " · ĐVT: " + dvt + "</text>" +
                "</svg>";

            return "data:image/svg+xml;charset=UTF-8," + Uri.EscapeDataString(svg);
        }

        public static MoTaDayDuSanPham XayDungMoTa(SanPham sp, string tenLoai, IReadOnlyList<MatHang> tuyChon)
        {
            var thuongHieu = (sp.ThuongHieu ?? "").Trim();
            var loai = !string.IsNullOrWhiteSpace(tenLoai) ? tenLoai : "Văn phòng phẩm";
            var dvt = !string.IsNullOrWhiteSpace(sp.DonViTinh) ? sp.DonViTinh : "Cái";
            var ten = sp.TenSanPham ?? "Sản phẩm văn phòng phẩm";
            var tenThap = (ten + " " + loai).ToLowerInvariant();

            var cacPhanLoai = (tuyChon ?? new MatHang[0])
                .Where(x => !string.IsNullOrWhiteSpace(x.TenTuyChon))
                .Select(x => ChuanHoaTenPhanLoai(sp.TenSanPham, x.TenTuyChon))
                .ToList();

            var moTaNgan = new List<string>();
            if (!LaMoTaDemo(sp.MoTa))
            {
                foreach (var dong in sp.MoTa.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var trimmed = dong.Trim();
                    if (!string.IsNullOrEmpty(trimmed)) moTaNgan.Add(trimmed);
                }
            }

            string gioiThieu;
            var dacDiem = new List<string>();
            var baoQuan = new List<string>();

            if (tenThap.Contains("bấm kim") || tenThap.Contains("ghim") || tenThap.Contains("kẹp"))
            {
                if (moTaNgan.Count == 0)
                {
                    moTaNgan.Add("Thân máy chắc tay, trợ lực bấm nhẹ, ghim bám chắc tài liệu không bị kẹt kim.");
                    moTaNgan.Add("Tương thích chuẩn kim phổ thông tại văn phòng, trường học và gia đình.");
                    moTaNgan.Add("Thiết kế gọn gàng, bề mặt hoàn thiện mịn đẹp, bền bỉ theo thời gian.");
                }
                gioiThieu = ten + " là dụng cụ không thể thiếu trên mọi bàn làm việc, giúp cố định hồ sơ, chứng từ và bài tập gọn gàng chỉ với một thao tác bấm êm ái. Sản phẩm được hoàn thiện chắc chắn, độ bền cao và phù hợp sử dụng liên tục hằng ngày.";
                dacDiem.Add("Cơ chế lò xo đàn hồi ổn định giúp bấm nhẹ tay, hạn chế cong hoặc kẹt kim.");
                dacDiem.Add("Đế chống trượt tạo cảm giác vững chắc khi đặt bấm trực tiếp trên mặt bàn.");
                dacDiem.Add("Hỗ trợ đóng gọn gàng nhiều tờ giấy A4 cùng lúc, tiết kiệm thời gian sắp xếp hồ sơ.");
                dacDiem.Add("Đa dạng phân loại kích cỡ và màu sắc để đồng bộ với phong cách bàn làm việc.");
                baoQuan.Add("Sử dụng đúng cỡ kim tương ứng với phân loại bấm kim đã chọn.");
                baoQuan.Add("Bảo quản nơi khô ráo, tránh môi trường ẩm ướt để lõi thép luôn trơn tru.");
            }
            else if (tenThap.Contains("bút") || tenThap.Contains("viết"))
            {
                if (moTaNgan.Count == 0)
                {
                    moTaNgan.Add("Đầu ngòi gia công mượt mà cho nét chữ đều, ra mực liên tục không bị tắc.");
                    moTaNgan.Add("Mực mau khô, hạn chế lem nhòe khi ghi chép nhanh trên nhiều loại giấy.");
                    moTaNgan.Add("Thân bút cân đối, cầm chắc tay giúp giảm mỏi khi viết hoặc học bài lâu.");
                }
                gioiThieu = ten + " mang đến trải nghiệm viết trơn tru, rõ nét cho học sinh, sinh viên và nhân viên văn phòng. Thiết kế tối giản, vừa vặn tay cầm kết hợp dòng mực chất lượng cao giúp từng trang ghi chép luôn sạch đẹp và chuyên nghiệp.";
                dacDiem.Add("Ngòi viết ổn định, lướt êm trên giấy mà không làm xước hay hằn mặt sau.");
                dacDiem.Add("Màu mực tươi sáng, bám giấy tốt và nhanh khô ngay sau khi viết.");
                dacDiem.Add("Thiết kế gọn nhẹ, có kẹp cài tiện lợi vào bìa sổ hoặc túi áo.");
                dacDiem.Add("Phù hợp ghi chú bài giảng, ký tài liệu, viết nhật ký và phác thảo hằng ngày.");
                baoQuan.Add("Đậy nắp hoặc bấm thu ngòi sau khi sử dụng để tránh khô mực hoặc va đập đầu bi.");
                baoQuan.Add("Bảo quản ở nhiệt độ phòng, tránh ánh nắng chiếu trực tiếp.");
            }
            else if (tenThap.Contains("sổ") || tenThap.Contains("vở") || tenThap.Contains("tập") || tenThap.Contains("giấy"))
            {
                if (moTaNgan.Count == 0)
                {
                    moTaNgan.Add("Chất giấy mịn đẹp, bám mực tốt, hạn chế tối đa tình trạng thấm nhòe sang mặt sau.");
                    moTaNgan.Add("Màu giấy dịu mắt, giảm chói lóa khi đọc và ghi chép dưới ánh đèn.");
                    moTaNgan.Add("Đóng gáy chắc chắn, dễ lật mở phẳng trên bàn học và bàn làm việc.");
                }
                gioiThieu = ten + " được tuyển chọn với bề mặt giấy láng mịn và định lượng đạt chuẩn, đáp ứng tốt nhu cầu ghi chép, in ấn và lưu trữ tài liệu mỗi ngày. Phù hợp cho môi trường công sở, học đường cũng như sáng tạo cá nhân.";
                dacDiem.Add("Bề mặt giấy phẳng mịn, tương thích tốt với bút bi, bút gel, bút máy và bút highlight.");
                dacDiem.Add("Độ trắng tự nhiên giúp bảo vệ thị lực khi làm việc nhiều giờ liên tục.");
                dacDiem.Add("Cắt xén sắc nét, kích thước chuẩn xác và dễ dàng lưu trữ trong bìa hồ sơ.");
                dacDiem.Add("Đa dạng phân loại kích cỡ và quy cách phù hợp nhiều mục đích sử dụng.");
                baoQuan.Add("Bảo quản nơi khô thoáng, tránh độ ẩm cao làm cong mép giấy.");
                baoQuan.Add("Đặt trên bề mặt phẳng để giữ phom dáng giấy/sổ luôn ngay ngắn.");
            }
            else if (tenThap.Contains("bảng"))
            {
                if (moTaNgan.Count == 0)
                {
                    moTaNgan.Add("Bề mặt phẳng mịn, dễ viết, dễ ghim và lau sạch nhanh chóng không để lại vệt mờ.");
                    moTaNgan.Add("Khung viền gia công chắc chắn, bo góc an toàn khi sử dụng tại lớp học hoặc văn phòng.");
                    moTaNgan.Add("Trọng lượng hợp lý, dễ treo tường hoặc di chuyển linh hoạt theo nhu cầu.");
                }
                gioiThieu = ten + " giúp trình bày ý tưởng, lên kế hoạch công việc và hỗ trợ giảng dạy trực quan hơn bao giờ hết. Bề mặt chất lượng cao kết hợp khung viền bền chắc mang lại độ ổn định lâu dài cho không gian học tập và văn phòng.";
                dacDiem.Add("Bề mặt chống lóa nhẹ, hiển thị nội dung rõ ràng từ nhiều góc nhìn.");
                dacDiem.Add("Kết cấu khung cứng cáp, thẩm mỹ, phù hợp nhiều phong cách nội thất.");
                dacDiem.Add("Tiện lợi cho họp nhóm, ghi chú lịch làm việc, nhắc việc hoặc luyện viết.");
                dacDiem.Add("Dễ vệ sinh bề mặt và sử dụng bền bỉ trong thời gian dài.");
                baoQuan.Add("Lau bảng bằng khăn mềm sau mỗi buổi sử dụng, tránh dùng vật sắc nhọn cào lên bề mặt.");
                baoQuan.Add("Đặt nơi khô ráo, tránh nước đọng vào phần khung viền.");
            }
            else
            {
                if (moTaNgan.Count == 0)
                {
                    moTaNgan.Add("Thiết kế tiện dụng, hỗ trợ sắp xếp góc học tập và làm việc khoa học hơn.");
                    moTaNgan.Add("Chất liệu bền bỉ, an toàn cho sử dụng hằng ngày tại văn phòng và trường học.");
                    moTaNgan.Add("Kiểu dáng tinh tế, dễ phối cùng các sản phẩm văn phòng phẩm khác.");
                }
                gioiThieu = ten + " là lựa chọn thiết thực giúp tối ưu hóa năng suất học tập và công việc văn phòng hằng ngày. Sản phẩm được Góc Văn Phòng kiểm tra kỹ về chất lượng hoàn thiện trước khi đóng gói giao đến tay khách hàng.";
                dacDiem.Add("Hoàn thiện tỉ mỉ, độ bền cao, tối ưu cho tần suất sử dụng thường xuyên.");
                dacDiem.Add("Kích thước tiêu chuẩn, dễ dàng cất gọn trong hộp bút, ngăn bàn hoặc kệ hồ sơ.");
                dacDiem.Add("Thao tác sử dụng đơn giản, thân thiện với cả học sinh lẫn nhân viên văn phòng.");
                dacDiem.Add("Đóng gói cẩn thận khi giao hàng, đảm bảo nguyên vẹn khi nhận.");
                baoQuan.Add("Vệ sinh nhẹ bằng khăn khô và cất giữ nơi khô ráo sau khi sử dụng.");
                baoQuan.Add("Tránh tiếp xúc nguồn nhiệt cao hoặc hóa chất tẩy rửa mạnh.");
            }

            var thongSo = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Tên sản phẩm", ten),
                new KeyValuePair<string, string>("Danh mục", loai)
            };
            if (!string.IsNullOrEmpty(thuongHieu))
            {
                thongSo.Add(new KeyValuePair<string, string>("Thương hiệu", thuongHieu));
            }
            thongSo.Add(new KeyValuePair<string, string>("Đơn vị tính", dvt));
            thongSo.Add(new KeyValuePair<string, string>("Mã quản lý", "#" + sp.MaSanPham));
            if (cacPhanLoai.Count > 0)
            {
                thongSo.Add(new KeyValuePair<string, string>("Phân loại hiện có", string.Join(" · ", cacPhanLoai)));
            }
            thongSo.Add(new KeyValuePair<string, string>("Thanh toán", "Thanh toán khi nhận hàng (COD)"));
            thongSo.Add(new KeyValuePair<string, string>("Giao hàng", "Miễn phí vận chuyển cho đơn từ 300.000 đ"));

            return new MoTaDayDuSanPham
            {
                MoTaNgan = moTaNgan,
                GioiThieu = gioiThieu,
                DacDiemNoiBat = dacDiem,
                ThongSo = thongSo,
                HuongDanBaoQuan = baoQuan
            };
        }

        private static string CatChuoi(string s, int max)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= max) return s;
            return s.Substring(0, max - 1) + "…";
        }

        private static string ThoatXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (var c in s)
            {
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&apos;"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }
}
