using System.Data.Entity;

namespace Nhom9_QuanLyVanPhongPham.Models
{
    public class CuaHangDb : DbContext
    {
        static CuaHangDb()
        {
            Database.SetInitializer<CuaHangDb>(null);
        }

        public CuaHangDb() : base("name=QLVanPhongPhamEntities")
        {
            Configuration.LazyLoadingEnabled = false;
            Configuration.ProxyCreationEnabled = false;
        }

        public DbSet<DanhGia> DanhGia { get; set; }
        public DbSet<MaGiamGia> MaGiamGia { get; set; }
        public DbSet<MaGiamGiaSuDung> MaGiamGiaSuDung { get; set; }
        public DbSet<LichSuKho> LichSuKho { get; set; }
        public DbSet<LoaiSanPham> LoaiSanPham { get; set; }
        public DbSet<SanPham> SanPham { get; set; }
        public DbSet<HinhAnhSanPham> HinhAnhSanPham { get; set; }
        public DbSet<BienTheSanPham> BienTheSanPham { get; set; }
        public DbSet<TaiKhoan> TaiKhoan { get; set; }
        public DbSet<DatLaiMatKhau> DatLaiMatKhau { get; set; }
        public DbSet<YeuThich> YeuThich { get; set; }
        public DbSet<KhuyenMai> KhuyenMai { get; set; }
        public DbSet<SanPhamKhuyenMai> SanPhamKhuyenMai { get; set; }
        public DbSet<DonHang> DonHang { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHang { get; set; }
        public DbSet<LichSuTrangThaiDonHang> LichSuTrangThaiDonHang { get; set; }

        protected override void OnModelCreating(DbModelBuilder model)
        {
            model.Entity<MaGiamGia>().Property(row => row.PhanTram).HasPrecision(5, 2);
            model.HasDefaultSchema("dbo");
            model.Entity<KhuyenMai>().Property(row => row.PhanTramGiam).HasPrecision(5, 2);
            model.Entity<DonHang>().HasMany(row => row.ChiTiet).WithRequired(row => row.DonHang)
                .HasForeignKey(row => row.MaDonHang).WillCascadeOnDelete(false);
            model.Entity<DonHang>().HasMany(row => row.LichSu).WithRequired(row => row.DonHang)
                .HasForeignKey(row => row.MaDonHang).WillCascadeOnDelete(false);
        }
    }
}
