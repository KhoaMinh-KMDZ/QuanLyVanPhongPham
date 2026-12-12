using System;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Nhom9_QuanLyVanPhongPham.Models;
using Nhom9_QuanLyVanPhongPham.Services;
using Nhom9_QuanLyVanPhongPham.ViewModels;

namespace Nhom9_QuanLyVanPhongPham.Controllers
{
    public class QuanLyMaGiamGiaController : AdminController
    {
        private const decimal TienToiDa = 9999999999999999.99m;

        [HttpGet]
        public ActionResult Index()
        {
            return View(Db.MaGiamGia.AsNoTracking().OrderBy(row => row.Ma).ToList());
        }

        [HttpGet]
        public ActionResult Sua(string id)
        {
            var ma = DonHangService.ChuanHoaMa(id);
            if (ma == null)
                return View(new MaGiamGiaNhap { TrangThai = true, DonToiThieu = 0, LuotToiDa = 100 });
            var row = Db.MaGiamGia.Find(ma);
            if (row == null) return HttpNotFound();
            ViewBag.MaHienTai = row.Ma;
            return View(new MaGiamGiaNhap
            {
                Ma = row.Ma, PhanTram = row.PhanTram, SoTien = row.SoTien, DonToiThieu = row.DonToiThieu,
                HetHan = row.HetHan, LuotToiDa = row.LuotToiDa, TrangThai = row.TrangThai
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Sua(string id, MaGiamGiaNhap model)
        {
            var ma = DonHangService.ChuanHoaMa(id);
            ViewBag.MaHienTai = ma;
            if ((model.PhanTram.HasValue == model.SoTien.HasValue) ||
                (model.PhanTram.HasValue && (model.PhanTram <= 0m || model.PhanTram > 100m || Math.Round(model.PhanTram.Value, 2) != model.PhanTram.Value)) ||
                (model.SoTien.HasValue && !TienHopLe(model.SoTien.Value, false)))
                ModelState.AddModelError("", "Nhập một hình thức giảm hợp lệ: phần trăm lớn hơn 0 đến 100 hoặc số tiền dương.");
            if (model.DonToiThieu.HasValue && !TienHopLe(model.DonToiThieu.Value, true))
                ModelState.AddModelError(nameof(model.DonToiThieu), "Tổng tiền tối thiểu không hợp lệ.");
            if (!ModelState.IsValid) return View(model);

            try
            {
                using (var giaoDich = Db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var row = ma != null ? Db.MaGiamGia.Find(ma) : new MaGiamGia { Ma = DonHangService.ChuanHoaMa(model.Ma) };
                    if (row == null) return HttpNotFound();
                    if (ma == null && Db.MaGiamGia.Any(x => x.Ma == row.Ma))
                    {
                        ModelState.AddModelError(nameof(model.Ma), "Mã đã tồn tại.");
                        return View(model);
                    }
                    if (model.LuotToiDa.Value < row.LuotDaDung)
                    {
                        ModelState.AddModelError(nameof(model.LuotToiDa), "Tổng lượt không được ít hơn số lượt đã dùng.");
                        return View(model);
                    }
                    row.PhanTram = model.PhanTram;
                    row.SoTien = model.SoTien;
                    row.DonToiThieu = model.DonToiThieu.Value;
                    row.HetHan = model.HetHan.Value;
                    row.LuotToiDa = model.LuotToiDa.Value;
                    row.TrangThai = model.TrangThai;
                    if (ma == null) Db.MaGiamGia.Add(row);
                    Db.SaveChanges();
                    giaoDich.Commit();
                }
                TempData["ThongBao"] = "Đã lưu mã giảm giá.";
                return RedirectToAction("Index");
            }
            catch (Exception ex) when (DonHangService.LaLoiKhoa(ex))
            {
                ModelState.AddModelError("", "Mã đang được cập nhật hoặc dùng để đặt hàng. Thử lại sau.");
                return View(model);
            }
        }

        private static bool TienHopLe(decimal giaTri, bool choPhepKhong)
        {
            return (choPhepKhong ? giaTri >= 0 : giaTri > 0) && giaTri <= TienToiDa && giaTri == Math.Round(giaTri, 2);
        }
    }
}
