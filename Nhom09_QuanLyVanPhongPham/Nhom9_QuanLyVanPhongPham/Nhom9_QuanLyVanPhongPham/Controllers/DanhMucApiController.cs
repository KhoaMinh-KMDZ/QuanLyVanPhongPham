using System;
using System.Linq;
using System.Web.Http;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    [RoutePrefix("api")]
    public class DanhMucApiController : ApiController
    {
        private readonly CuaHangDb db = new CuaHangDb();

        [HttpGet, Route("danh-muc")]
        public IHttpActionResult DanhMuc()
        {
            return Ok(db.LoaiSanPham.AsNoTracking().OrderBy(row => row.TenLoai)
                .Select(row => new { row.MaLoai, row.MaLoaiCha, row.TenLoai, row.MoTa }).ToList());
        }

        [HttpGet, Route("san-pham")]
        public IHttpActionResult SanPham(int? maLoai = null, int trang = 1, string tuKhoa = null)
        {
            const int soDong = 24;
            trang = Math.Max(1, Math.Min(trang, int.MaxValue / soDong));
            var danhMuc = new DanhMucHang(db);
            var hang = danhMuc.DanhSachGoc;
            if (maLoai.HasValue)
                hang = hang.Where(row => row.MaLoai == maLoai.Value
                    || db.LoaiSanPham.Any(loai => loai.MaLoai == row.MaLoai && loai.MaLoaiCha == maLoai.Value));
            tuKhoa = tuKhoa?.Trim();
            if (!string.IsNullOrEmpty(tuKhoa))
            {
                var chuanHoa = ChuanHoaTuKhoa(tuKhoa);
                hang = hang.Where(row => row.TenSanPham.Contains(tuKhoa)
                    || (chuanHoa.Length > 0 && row.TenTimKiem.Contains(chuanHoa)));
            }
            var rows = hang.OrderBy(row => row.TenSanPham).ThenBy(row => row.MaSanPham)
                .Skip((trang - 1) * soDong).Take(soDong + 1).ToList();
            var tomTat = danhMuc.TomTat(rows.Take(soDong).ToList());
            return Ok(new
            {
                Trang = trang, CoTrangSau = rows.Count > soDong,
                SanPham = tomTat.Select(sp => new
                {
                    sp.MaSanPham, sp.TenSanPham, sp.HinhAnh, sp.GiaBan, sp.CoTuyChon, ConHang = sp.SoLuongTon > 0,
                    thuongHieu = sp.ThuongHieu, donViTinh = sp.DonViTinh
                })
            });
        }

        [HttpGet, Route("san-pham/{id:int}")]
        public IHttpActionResult ChiTiet(int id)
        {
            var danhMuc = new DanhMucHang(db);
            var sp = danhMuc.DanhSachGoc.SingleOrDefault(row => row.MaSanPham == id);
            if (sp == null)
                return NotFound();
            var anh = db.HinhAnhSanPham.Where(row => row.MaSanPham == id)
                .OrderBy(row => row.ThuTu).ThenBy(row => row.MaHinhAnh).Select(row => new { row.DuongDan, row.ChuThich }).ToList();
            return Ok(new
            {
                sp.MaSanPham, sp.TenSanPham, sp.MaLoai, sp.HinhAnh, sp.MoTa, AnhBoSung = anh,
                thuongHieu = sp.ThuongHieu, donViTinh = sp.DonViTinh,
                TuyChon = danhMuc.TuyChon(id).Select(row => new
                {
                    row.MaSanPham, row.TenTuyChon, row.GiaBan, ConHang = row.SoLuongTon > 0,
                    thuongHieu = row.ThuongHieu, donViTinh = row.DonViTinh
                })
            });
        }

        private static string ChuanHoaTuKhoa(string tuKhoa)
        {
            var sb = new System.Text.StringBuilder(tuKhoa.Length);
            foreach (var kyTu in tuKhoa.Normalize(System.Text.NormalizationForm.FormD))
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(kyTu) == System.Globalization.UnicodeCategory.NonSpacingMark)
                    continue;
                var thuong = char.ToLowerInvariant(kyTu);
                sb.Append(thuong == 'đ' ? 'd' : thuong);
            }
            return sb.ToString();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}
