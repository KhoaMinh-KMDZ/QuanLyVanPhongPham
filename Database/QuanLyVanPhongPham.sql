/* ============================================================================
   QuanLyVanPhongPham.sql  -  SQL v2 - Nhóm 9 - Quản lý văn phòng phẩm
   Dùng cho CẢ HAI trường hợp:
     (a) máy chưa có database  -> tạo mới toàn bộ
     (b) máy đã có database cũ -> tự bổ sung cột, bảng, ràng buộc, index còn thiếu
   Chạy lại nhiều lần vẫn an toàn (mỗi bước đều kiểm tra tồn tại trước).
   Thay thế: Database.txt, NangCap_GiaiDoan2.sql, NangCap_GiaiDoan3.sql,
             CapNhatDatabase_PhanKhoa.sql
   Lưu ý: mở file bằng SSMS với mã hóa UTF-8 để không lỗi tiếng Việt.
   ============================================================================ */
USE master;
GO
IF DB_ID(N'QLVanPhongPham') IS NULL
    CREATE DATABASE QLVanPhongPham;
GO
USE QLVanPhongPham;
GO

/* ---------------------------------------------------------------- 1. BẢNG */

IF OBJECT_ID(N'dbo.LoaiSanPham', N'U') IS NULL
    CREATE TABLE dbo.LoaiSanPham
    (
        MaLoai INT IDENTITY(1,1) CONSTRAINT PK_LoaiSanPham PRIMARY KEY,
        TenLoai NVARCHAR(100) NOT NULL CONSTRAINT UQ_LoaiSanPham_TenLoai UNIQUE,
        MoTa NVARCHAR(500) NULL,
        MaLoaiCha INT NULL CONSTRAINT FK_LoaiSanPham_Cha REFERENCES dbo.LoaiSanPham(MaLoai)
    );
GO

IF OBJECT_ID(N'dbo.SanPham', N'U') IS NULL
    CREATE TABLE dbo.SanPham
    (
        MaSanPham INT IDENTITY(1,1) CONSTRAINT PK_SanPham PRIMARY KEY,
        TenSanPham NVARCHAR(200) NOT NULL,
        DonGia DECIMAL(18,2) NOT NULL CONSTRAINT CK_SanPham_DonGia CHECK (DonGia >= 0),
        SoLuongTon INT NOT NULL CONSTRAINT DF_SanPham_SoLuongTon DEFAULT 0
            CONSTRAINT CK_SanPham_SoLuongTon CHECK (SoLuongTon >= 0),
        HinhAnh NVARCHAR(255) NULL,
        MoTa NVARCHAR(MAX) NULL,   -- mỗi dòng là một gạch đầu dòng trên trang chi tiết
        MaLoai INT NOT NULL CONSTRAINT FK_SanPham_LoaiSanPham REFERENCES dbo.LoaiSanPham(MaLoai),
        TrangThai BIT NOT NULL CONSTRAINT DF_SanPham_TrangThai DEFAULT 1   -- 1: đang bán; 0: ngừng bán
    );
GO

IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NULL
    CREATE TABLE dbo.TaiKhoan
    (
        MaTaiKhoan INT IDENTITY(1,1) CONSTRAINT PK_TaiKhoan PRIMARY KEY,
        TenDangNhap NVARCHAR(50) NOT NULL CONSTRAINT UQ_TaiKhoan_TenDangNhap UNIQUE,
        MatKhauMaHoa NVARCHAR(255) NOT NULL,   -- pbkdf2-sha256$vòng$salt$khóa
        HoTen NVARCHAR(100) NOT NULL,
        Email NVARCHAR(150) NOT NULL CONSTRAINT UQ_TaiKhoan_Email UNIQUE,
        SoDienThoai VARCHAR(15) NULL,
        DiaChi NVARCHAR(255) NULL,
        VaiTro BIT NOT NULL CONSTRAINT DF_TaiKhoan_VaiTro DEFAULT 0,          -- 1: admin
        LaNhanVien BIT NOT NULL CONSTRAINT DF_TaiKhoan_LaNhanVien DEFAULT 0,  -- 1: nhân viên (VaiTro phải = 0)
        TrangThai BIT NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai DEFAULT 1,    -- 1: hoạt động; 0: bị khóa
        NgayTao DATETIME2 NOT NULL CONSTRAINT DF_TaiKhoan_NgayTao DEFAULT SYSDATETIME(),
        CONSTRAINT CK_TaiKhoan_Quyen CHECK (VaiTro = 0 OR LaNhanVien = 0)
    );
GO

IF OBJECT_ID(N'dbo.KhuyenMai', N'U') IS NULL
    CREATE TABLE dbo.KhuyenMai
    (
        MaKhuyenMai INT IDENTITY(1,1) CONSTRAINT PK_KhuyenMai PRIMARY KEY,
        TenKhuyenMai NVARCHAR(200) NOT NULL,
        MoTa NVARCHAR(500) NULL,
        PhanTramGiam DECIMAL(5,2) NOT NULL,
        NgayBatDau DATETIME2 NOT NULL,
        NgayKetThuc DATETIME2 NOT NULL,
        TrangThai BIT NOT NULL CONSTRAINT DF_KhuyenMai_TrangThai DEFAULT 1,
        CONSTRAINT CK_KhuyenMai_PhanTramGiam CHECK (PhanTramGiam BETWEEN 0 AND 100),
        CONSTRAINT CK_KhuyenMai_ThoiGian CHECK (NgayKetThuc >= NgayBatDau)
    );
GO

IF OBJECT_ID(N'dbo.SanPhamKhuyenMai', N'U') IS NULL
    CREATE TABLE dbo.SanPhamKhuyenMai
    (
        MaSanPham INT NOT NULL,
        MaKhuyenMai INT NOT NULL,
        CONSTRAINT PK_SanPhamKhuyenMai PRIMARY KEY (MaSanPham, MaKhuyenMai),
        CONSTRAINT FK_SPKM_SanPham FOREIGN KEY (MaSanPham) REFERENCES dbo.SanPham(MaSanPham),
        CONSTRAINT FK_SPKM_KhuyenMai FOREIGN KEY (MaKhuyenMai) REFERENCES dbo.KhuyenMai(MaKhuyenMai)
    );
GO

IF OBJECT_ID(N'dbo.DonHang', N'U') IS NULL
    CREATE TABLE dbo.DonHang
    (
        MaDonHang INT IDENTITY(1,1) CONSTRAINT PK_DonHang PRIMARY KEY,
        MaTaiKhoan INT NOT NULL CONSTRAINT FK_DonHang_TaiKhoan REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        NgayDat DATETIME2 NOT NULL CONSTRAINT DF_DonHang_NgayDat DEFAULT SYSDATETIME(),
        NgayGiaoDuKien DATETIME2 NULL,
        NgayHoanThanh DATETIME2 NULL,
        DaTruTon BIT NOT NULL CONSTRAINT DF_DonHang_DaTruTon DEFAULT 0,
        TenNguoiNhan NVARCHAR(100) NOT NULL,
        SoDienThoaiNhan VARCHAR(15) NOT NULL,
        DiaChiNhan NVARCHAR(255) NOT NULL,
        GhiChu NVARCHAR(500) NULL,
        TrangThai NVARCHAR(20) NOT NULL CONSTRAINT DF_DonHang_TrangThai DEFAULT N'ChoXacNhan',
        TongTien DECIMAL(18,2) NOT NULL CONSTRAINT CK_DonHang_TongTien CHECK (TongTien >= 0),   -- đã gồm phí ship, đã trừ mã giảm
        PhiVanChuyen DECIMAL(18,2) NOT NULL CONSTRAINT DF_DonHang_PhiVanChuyen DEFAULT 0
            CONSTRAINT CK_DonHang_PhiVanChuyen CHECK (PhiVanChuyen >= 0),
        GhiChuNoiBo NVARCHAR(500) NULL,
        TienGiamTheoMa DECIMAL(18,2) NOT NULL CONSTRAINT DF_DonHang_TienGiamTheoMa DEFAULT 0
            CONSTRAINT CK_DonHang_TienGiamTheoMa CHECK (TienGiamTheoMa >= 0),
        MaGiamGiaLucDat NVARCHAR(32) NULL,
        CONSTRAINT CK_DonHang_TrangThai CHECK
            (TrangThai IN (N'ChoXacNhan', N'DaXacNhan', N'DangGiao', N'HoanThanh', N'DaHuy'))
    );
GO

IF OBJECT_ID(N'dbo.ChiTietDonHang', N'U') IS NULL
    CREATE TABLE dbo.ChiTietDonHang
    (
        MaDonHang INT NOT NULL,
        MaSanPham INT NOT NULL,
        TenSanPhamLucDat NVARCHAR(200) NULL,
        TenTuyChonLucDat NVARCHAR(100) NULL,
        SoLuong INT NOT NULL CONSTRAINT CK_ChiTietDonHang_SoLuong CHECK (SoLuong > 0),
        DonGia DECIMAL(18,2) NOT NULL CONSTRAINT CK_ChiTietDonHang_DonGia CHECK (DonGia >= 0),
        CONSTRAINT PK_ChiTietDonHang PRIMARY KEY (MaDonHang, MaSanPham),
        CONSTRAINT FK_ChiTietDonHang_DonHang FOREIGN KEY (MaDonHang) REFERENCES dbo.DonHang(MaDonHang),
        CONSTRAINT FK_ChiTietDonHang_SanPham FOREIGN KEY (MaSanPham) REFERENCES dbo.SanPham(MaSanPham)
    );
GO

IF OBJECT_ID(N'dbo.HinhAnhSanPham', N'U') IS NULL
    CREATE TABLE dbo.HinhAnhSanPham
    (
        MaHinhAnh INT IDENTITY(1,1) CONSTRAINT PK_HinhAnhSanPham PRIMARY KEY,
        MaSanPham INT NOT NULL CONSTRAINT FK_HinhAnhSanPham_SanPham REFERENCES dbo.SanPham(MaSanPham),
        DuongDan NVARCHAR(255) NOT NULL,
        ChuThich NVARCHAR(200) NULL,
        ThuTu INT NOT NULL CONSTRAINT DF_HinhAnhSanPham_ThuTu DEFAULT 0
            CONSTRAINT CK_HinhAnhSanPham_ThuTu CHECK (ThuTu >= 0)
    );
GO

-- Biến thể: mỗi tùy chọn (màu, quy cách) là một dòng SanPham riêng, nối về sản phẩm gốc.
IF OBJECT_ID(N'dbo.BienTheSanPham', N'U') IS NULL
    CREATE TABLE dbo.BienTheSanPham
    (
        MaSanPham INT NOT NULL CONSTRAINT PK_BienTheSanPham PRIMARY KEY,
        MaSanPhamGoc INT NOT NULL,
        TenTuyChon NVARCHAR(100) NOT NULL,
        CONSTRAINT CK_BienTheSanPham_Ma CHECK (MaSanPham <> MaSanPhamGoc),
        CONSTRAINT UQ_BienTheSanPham_TuyChon UNIQUE (MaSanPhamGoc, TenTuyChon),
        CONSTRAINT FK_BienTheSanPham_SanPham FOREIGN KEY (MaSanPham) REFERENCES dbo.SanPham(MaSanPham),
        CONSTRAINT FK_BienTheSanPham_SanPhamGoc FOREIGN KEY (MaSanPhamGoc) REFERENCES dbo.SanPham(MaSanPham)
    );
GO

IF OBJECT_ID(N'dbo.LichSuTrangThaiDonHang', N'U') IS NULL
    CREATE TABLE dbo.LichSuTrangThaiDonHang
    (
        MaLichSu INT IDENTITY(1,1) CONSTRAINT PK_LichSuTrangThaiDonHang PRIMARY KEY,
        MaDonHang INT NOT NULL,
        MaTaiKhoan INT NOT NULL,
        TrangThai NVARCHAR(20) NOT NULL,
        ThoiDiem DATETIME2 NOT NULL CONSTRAINT DF_LichSuTrangThaiDonHang_ThoiDiem DEFAULT SYSDATETIME(),
        LyDo NVARCHAR(500) NULL,
        CONSTRAINT CK_LichSuTrangThaiDonHang_TrangThai CHECK
            (TrangThai IN (N'ChoXacNhan', N'DaXacNhan', N'DangGiao', N'HoanThanh', N'DaHuy')),
        CONSTRAINT FK_LichSuTrangThaiDonHang_DonHang FOREIGN KEY (MaDonHang) REFERENCES dbo.DonHang(MaDonHang),
        CONSTRAINT FK_LichSuTrangThaiDonHang_TaiKhoan FOREIGN KEY (MaTaiKhoan) REFERENCES dbo.TaiKhoan(MaTaiKhoan)
    );
GO

IF OBJECT_ID(N'dbo.DanhGia', N'U') IS NULL
    CREATE TABLE dbo.DanhGia
    (
        MaSanPham INT NOT NULL REFERENCES dbo.SanPham(MaSanPham),
        MaTaiKhoan INT NOT NULL REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        SoSao INT NOT NULL CHECK (SoSao BETWEEN 1 AND 5),
        BinhLuan NVARCHAR(500) NOT NULL,
        NgayTao DATETIME2 NOT NULL,
        CONSTRAINT PK_DanhGia PRIMARY KEY (MaSanPham, MaTaiKhoan)   -- mỗi khách đánh giá một sản phẩm một lần
    );
GO

IF OBJECT_ID(N'dbo.LichSuKho', N'U') IS NULL
    CREATE TABLE dbo.LichSuKho
    (
        MaLichSu INT IDENTITY PRIMARY KEY,
        MaSanPham INT NOT NULL REFERENCES dbo.SanPham(MaSanPham),
        MaTaiKhoan INT NOT NULL REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        MaDonHang INT NULL REFERENCES dbo.DonHang(MaDonHang),
        Loai NVARCHAR(16) NOT NULL CHECK (Loai IN (N'Nhap', N'Xuat', N'Hoan', N'DieuChinh')),
        SoLuongThayDoi INT NOT NULL CHECK (SoLuongThayDoi <> 0),
        TonSau INT NOT NULL CHECK (TonSau >= 0),
        GhiChu NVARCHAR(255) NULL,
        ThoiDiem DATETIME2 NOT NULL
    );
GO

IF OBJECT_ID(N'dbo.MaGiamGia', N'U') IS NULL
    CREATE TABLE dbo.MaGiamGia
    (
        Ma NVARCHAR(32) NOT NULL PRIMARY KEY,
        PhanTram DECIMAL(5,2) NULL,
        SoTien DECIMAL(18,2) NULL,
        DonToiThieu DECIMAL(18,2) NOT NULL CHECK (DonToiThieu >= 0),
        HetHan DATETIME2 NOT NULL,
        LuotToiDa INT NOT NULL CHECK (LuotToiDa > 0),
        LuotDaDung INT NOT NULL DEFAULT 0,
        TrangThai BIT NOT NULL DEFAULT 1,
        CONSTRAINT CK_MaGiamGia_HinhThuc CHECK
            ((PhanTram IS NOT NULL AND PhanTram > 0 AND PhanTram <= 100 AND SoTien IS NULL)
          OR (PhanTram IS NULL AND SoTien IS NOT NULL AND SoTien > 0)),
        CONSTRAINT CK_MaGiamGia_Luot CHECK (LuotDaDung BETWEEN 0 AND LuotToiDa)
    );
GO

/* ------------------------------------- 2. NÂNG CẤP DATABASE CŨ (cột còn thiếu) */

IF COL_LENGTH(N'dbo.LoaiSanPham', N'MaLoaiCha') IS NULL
    ALTER TABLE dbo.LoaiSanPham ADD MaLoaiCha INT NULL;

IF COL_LENGTH(N'dbo.TaiKhoan', N'LaNhanVien') IS NULL
    ALTER TABLE dbo.TaiKhoan ADD LaNhanVien BIT NOT NULL
        CONSTRAINT DF_TaiKhoan_LaNhanVien DEFAULT 0;

IF COL_LENGTH(N'dbo.DonHang', N'NgayGiaoDuKien') IS NULL
    ALTER TABLE dbo.DonHang ADD NgayGiaoDuKien DATETIME2 NULL;
IF COL_LENGTH(N'dbo.DonHang', N'NgayHoanThanh') IS NULL
    ALTER TABLE dbo.DonHang ADD NgayHoanThanh DATETIME2 NULL;
IF COL_LENGTH(N'dbo.DonHang', N'DaTruTon') IS NULL
    ALTER TABLE dbo.DonHang ADD DaTruTon BIT NOT NULL CONSTRAINT DF_DonHang_DaTruTon DEFAULT 0;
IF COL_LENGTH(N'dbo.DonHang', N'PhiVanChuyen') IS NULL
    ALTER TABLE dbo.DonHang ADD PhiVanChuyen DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_DonHang_PhiVanChuyen DEFAULT 0
        CONSTRAINT CK_DonHang_PhiVanChuyen CHECK (PhiVanChuyen >= 0);
IF COL_LENGTH(N'dbo.DonHang', N'GhiChuNoiBo') IS NULL
    ALTER TABLE dbo.DonHang ADD GhiChuNoiBo NVARCHAR(500) NULL;
IF COL_LENGTH(N'dbo.DonHang', N'TienGiamTheoMa') IS NULL
    ALTER TABLE dbo.DonHang ADD TienGiamTheoMa DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_DonHang_TienGiamTheoMa DEFAULT 0
        CONSTRAINT CK_DonHang_TienGiamTheoMa CHECK (TienGiamTheoMa >= 0);
IF COL_LENGTH(N'dbo.DonHang', N'MaGiamGiaLucDat') IS NULL
    ALTER TABLE dbo.DonHang ADD MaGiamGiaLucDat NVARCHAR(32) NULL;

IF COL_LENGTH(N'dbo.ChiTietDonHang', N'TenSanPhamLucDat') IS NULL
    ALTER TABLE dbo.ChiTietDonHang ADD TenSanPhamLucDat NVARCHAR(200) NULL;
IF COL_LENGTH(N'dbo.ChiTietDonHang', N'TenTuyChonLucDat') IS NULL
    ALTER TABLE dbo.ChiTietDonHang ADD TenTuyChonLucDat NVARCHAR(100) NULL;
GO

/* Ghi nhận đơn nào đã dùng mã nào.
   - PK theo MaDonHang: một đơn chỉ dùng một mã.
   - UNIQUE (Ma, MaTaiKhoan): mỗi khách chỉ dùng một mã một lần.
   - Khi hủy đơn, code phải XÓA dòng này và trừ LuotDaDung để khách dùng lại được.
   Bảng này chưa có tác dụng cho tới khi code (DonHangService) được cập nhật. */
IF OBJECT_ID(N'dbo.MaGiamGiaSuDung', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MaGiamGiaSuDung
    (
        MaDonHang INT NOT NULL CONSTRAINT PK_MaGiamGiaSuDung PRIMARY KEY
            CONSTRAINT FK_MaGiamGiaSuDung_DonHang REFERENCES dbo.DonHang(MaDonHang),
        Ma NVARCHAR(32) NOT NULL CONSTRAINT FK_MaGiamGiaSuDung_MaGiamGia REFERENCES dbo.MaGiamGia(Ma),
        MaTaiKhoan INT NOT NULL CONSTRAINT FK_MaGiamGiaSuDung_TaiKhoan REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        NgayDung DATETIME2 NOT NULL CONSTRAINT DF_MaGiamGiaSuDung_NgayDung DEFAULT SYSDATETIME(),
        CONSTRAINT UQ_MaGiamGiaSuDung_Ma_TaiKhoan UNIQUE (Ma, MaTaiKhoan)
    );

    -- Đơn cũ đã dùng mã (chưa hủy): ghi lại, mỗi khách mỗi mã giữ đơn sớm nhất.
    INSERT dbo.MaGiamGiaSuDung (MaDonHang, Ma, MaTaiKhoan, NgayDung)
    SELECT d.MaDonHang, d.MaGiamGiaLucDat, d.MaTaiKhoan, d.NgayDat
    FROM (SELECT x.MaDonHang, x.MaGiamGiaLucDat, x.MaTaiKhoan, x.NgayDat,
                 ROW_NUMBER() OVER (PARTITION BY x.MaGiamGiaLucDat, x.MaTaiKhoan
                                    ORDER BY x.NgayDat, x.MaDonHang) AS rn
          FROM dbo.DonHang x
          WHERE x.MaGiamGiaLucDat IS NOT NULL AND x.TrangThai <> N'DaHuy') d
    WHERE d.rn = 1
      AND EXISTS (SELECT 1 FROM dbo.MaGiamGia g WHERE g.Ma = d.MaGiamGiaLucDat);
END;
GO

/* ------------------------------ 3. RÀNG BUỘC (batch riêng vì dùng cột vừa thêm) */

IF OBJECT_ID(N'dbo.FK_LoaiSanPham_Cha', N'F') IS NULL
    ALTER TABLE dbo.LoaiSanPham ADD CONSTRAINT FK_LoaiSanPham_Cha
        FOREIGN KEY (MaLoaiCha) REFERENCES dbo.LoaiSanPham(MaLoai);

IF OBJECT_ID(N'dbo.CK_TaiKhoan_Quyen', N'C') IS NULL
    ALTER TABLE dbo.TaiKhoan ADD CONSTRAINT CK_TaiKhoan_Quyen CHECK (VaiTro = 0 OR LaNhanVien = 0);

-- Đơn đã hoàn thành thì bắt buộc có ngày hoàn thành (doanh thu tính theo cột này).
UPDATE dbo.DonHang SET NgayHoanThanh = NgayDat
WHERE TrangThai = N'HoanThanh' AND NgayHoanThanh IS NULL;

IF OBJECT_ID(N'dbo.CK_DonHang_HoanThanh_Ngay', N'C') IS NULL
    ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_HoanThanh_Ngay
        CHECK (TrangThai <> N'HoanThanh' OR NgayHoanThanh IS NOT NULL);
GO

/* -------------------------------------------------------------- 4. INDEX */

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SanPham_Loai_TrangThai' AND object_id = OBJECT_ID(N'dbo.SanPham'))
    CREATE INDEX IX_SanPham_Loai_TrangThai ON dbo.SanPham(MaLoai, TrangThai);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LoaiSanPham_Cha' AND object_id = OBJECT_ID(N'dbo.LoaiSanPham'))
    CREATE INDEX IX_LoaiSanPham_Cha ON dbo.LoaiSanPham(MaLoaiCha);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_KhuyenMai_ThoiGian' AND object_id = OBJECT_ID(N'dbo.KhuyenMai'))
    CREATE INDEX IX_KhuyenMai_ThoiGian ON dbo.KhuyenMai(TrangThai, NgayBatDau, NgayKetThuc);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SanPhamKhuyenMai_KhuyenMai' AND object_id = OBJECT_ID(N'dbo.SanPhamKhuyenMai'))
    CREATE INDEX IX_SanPhamKhuyenMai_KhuyenMai ON dbo.SanPhamKhuyenMai(MaKhuyenMai);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChiTietDonHang_SanPham' AND object_id = OBJECT_ID(N'dbo.ChiTietDonHang'))
    CREATE INDEX IX_ChiTietDonHang_SanPham ON dbo.ChiTietDonHang(MaSanPham);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DanhGia_TaiKhoan' AND object_id = OBJECT_ID(N'dbo.DanhGia'))
    CREATE INDEX IX_DanhGia_TaiKhoan ON dbo.DanhGia(MaTaiKhoan);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HinhAnhSanPham_ThuTu' AND object_id = OBJECT_ID(N'dbo.HinhAnhSanPham'))
    CREATE INDEX IX_HinhAnhSanPham_ThuTu ON dbo.HinhAnhSanPham(MaSanPham, ThuTu, MaHinhAnh);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LichSuTrangThaiDonHang_DonHang' AND object_id = OBJECT_ID(N'dbo.LichSuTrangThaiDonHang'))
    CREATE INDEX IX_LichSuTrangThaiDonHang_DonHang ON dbo.LichSuTrangThaiDonHang(MaDonHang, ThoiDiem, MaLichSu);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LichSuKho_MaSanPham' AND object_id = OBJECT_ID(N'dbo.LichSuKho'))
    CREATE INDEX IX_LichSuKho_MaSanPham ON dbo.LichSuKho(MaSanPham, ThoiDiem DESC, MaLichSu DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LichSuKho_DonHang' AND object_id = OBJECT_ID(N'dbo.LichSuKho'))
    CREATE INDEX IX_LichSuKho_DonHang ON dbo.LichSuKho(MaDonHang);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonHang_TaiKhoan_NgayDat' AND object_id = OBJECT_ID(N'dbo.DonHang'))
    CREATE INDEX IX_DonHang_TaiKhoan_NgayDat ON dbo.DonHang(MaTaiKhoan, NgayDat DESC, MaDonHang DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonHang_TrangThai_NgayDat' AND object_id = OBJECT_ID(N'dbo.DonHang'))
    CREATE INDEX IX_DonHang_TrangThai_NgayDat ON dbo.DonHang(TrangThai, NgayDat DESC, MaDonHang DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonHang_TrangThai_NgayHoanThanh' AND object_id = OBJECT_ID(N'dbo.DonHang'))
    CREATE INDEX IX_DonHang_TrangThai_NgayHoanThanh ON dbo.DonHang(TrangThai, NgayHoanThanh) INCLUDE (TongTien);
GO

/* ------------------------------------------------ 5. DỮ LIỆU TỐI THIỂU */

/* Tài khoản admin để đăng nhập lần đầu.
   Tên đăng nhập: admin      Mật khẩu: Admin@12345
   ĐỔI MẬT KHẨU NGAY sau khi đăng nhập (menu tài khoản > Đổi mật khẩu),
   vì mật khẩu này nằm trong file nên ai đọc được repo đều biết. */
IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TenDangNhap = N'admin')
    INSERT dbo.TaiKhoan (TenDangNhap, MatKhauMaHoa, HoTen, Email, VaiTro, LaNhanVien, TrangThai)
    VALUES (N'admin',
            N'pbkdf2-sha256$600000$6YyAi0fX4gxgePl4m21EpQ==$70hOLZNdRu/5XCuyWZudP/HrjScX2QapUOAbZyIIY10=',
            N'Quản trị viên', N'admin@vanphongpham.local', 1, 0, 1);
GO

/* ------------------------------------------------- 6. HỢP ĐỒNG DATABASE V2 */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.LoaiSanPham', N'ThuTu') IS NULL
    ALTER TABLE dbo.LoaiSanPham ADD ThuTu INT NOT NULL
        CONSTRAINT DF_LoaiSanPham_ThuTu DEFAULT (0);

IF COL_LENGTH(N'dbo.SanPham', N'ThuongHieu') IS NULL
    ALTER TABLE dbo.SanPham ADD ThuongHieu NVARCHAR(100) NULL;

IF COL_LENGTH(N'dbo.SanPham', N'DonViTinh') IS NULL
    ALTER TABLE dbo.SanPham ADD DonViTinh NVARCHAR(30) NOT NULL
        CONSTRAINT DF_SanPham_DonViTinh DEFAULT (N'Cái');

IF COL_LENGTH(N'dbo.SanPham', N'NgayTao') IS NULL
BEGIN
    -- Ngày tạo của hàng cũ không có trong v1. Dùng mốc quy ước để không hiện nhãn Mới.
    ALTER TABLE dbo.SanPham ADD NgayTao DATETIME2 NOT NULL
        CONSTRAINT DF_SanPham_NgayTao_Cu DEFAULT (CONVERT(DATETIME2, '19000101', 112));
    ALTER TABLE dbo.SanPham DROP CONSTRAINT DF_SanPham_NgayTao_Cu;
    ALTER TABLE dbo.SanPham ADD CONSTRAINT DF_SanPham_NgayTao DEFAULT SYSDATETIME() FOR NgayTao;
END;

IF COL_LENGTH(N'dbo.TaiKhoan', N'CanDoiMatKhau') IS NULL
    ALTER TABLE dbo.TaiKhoan ADD CanDoiMatKhau BIT NOT NULL
        CONSTRAINT DF_TaiKhoan_CanDoiMatKhau DEFAULT (0);

IF OBJECT_ID(N'dbo.DatLaiMatKhau', N'U') IS NULL
    CREATE TABLE dbo.DatLaiMatKhau
    (
        MaToken NVARCHAR(64) NOT NULL CONSTRAINT PK_DatLaiMatKhau PRIMARY KEY,
        MaTaiKhoan INT NOT NULL CONSTRAINT FK_DatLaiMatKhau_TaiKhoan REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        HetHan DATETIME2 NOT NULL,
        DaDung BIT NOT NULL CONSTRAINT DF_DatLaiMatKhau_DaDung DEFAULT (0),
        NgayTao DATETIME2 NOT NULL CONSTRAINT DF_DatLaiMatKhau_NgayTao DEFAULT SYSDATETIME()
    );

IF OBJECT_ID(N'dbo.YeuThich', N'U') IS NULL
    CREATE TABLE dbo.YeuThich
    (
        MaTaiKhoan INT NOT NULL CONSTRAINT FK_YeuThich_TaiKhoan REFERENCES dbo.TaiKhoan(MaTaiKhoan),
        MaSanPham INT NOT NULL CONSTRAINT FK_YeuThich_SanPham REFERENCES dbo.SanPham(MaSanPham),
        NgayThem DATETIME2 NOT NULL CONSTRAINT DF_YeuThich_NgayThem DEFAULT SYSDATETIME(),
        CONSTRAINT PK_YeuThich PRIMARY KEY (MaTaiKhoan, MaSanPham)
    );

-- CI_AI giúp khớp dấu và hoa/thường; riêng đ/Đ cần đổi thành d/D trước.
-- Chỉ thay biểu thức v1, giữ nguyên cột đã nâng cấp ở các lần chạy lại.
IF NOT EXISTS (SELECT 1 FROM sys.computed_columns
    WHERE object_id = OBJECT_ID(N'dbo.SanPham') AND name = N'TenTimKiem'
        AND CHARINDEX(N'ThuongHieu', definition) > 0)
BEGIN
    IF COL_LENGTH(N'dbo.SanPham', N'TenTimKiem') IS NOT NULL
        ALTER TABLE dbo.SanPham DROP COLUMN TenTimKiem;
    EXEC sys.sp_executesql N'ALTER TABLE dbo.SanPham ADD TenTimKiem AS
        (CONVERT(NVARCHAR(301),
            LOWER(REPLACE(REPLACE(CONCAT(TenSanPham, N'' '', ThuongHieu) COLLATE Latin1_General_100_BIN2,
                N''đ'', N''d''), N''Đ'', N''D''))) COLLATE Latin1_General_100_CI_AI);';
END;

COMMIT TRANSACTION;
GO

/* ============================================================================
   Dữ liệu mẫu SQL v2, chạy sau phần tạo và nâng cấp CSDL ở trên.
   Danh mục tham khảo: https://smshop.vn/van-phong-pham
   Quy cách tham khảo: https://smshop.vn/but-gel-hh-sg-2600-12
                       https://smshop.vn/giay-note-pro-office-vang
   Tên nhóm, mô tả, giá và tồn dùng cho đồ án. NULL = chưa xác định thương hiệu.
   Tài khoản trên DB mới: admin/khach01/khach02 dùng Admin@12345;
   nv_01 ... nv_10 dùng nv01@12345 ... nv10@12345. Chỉ dùng để demo.
   DB cũ: giữ mã bán, giá, tồn, ảnh, mật khẩu và lịch sử của hàng hiện có.
   Dừng web trước khi chạy nâng cấp. Xem danh sách cần rà ở cuối kết quả.
   ============================================================================ */
USE QLVanPhongPham;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

IF COL_LENGTH(N'dbo.SanPham', N'ThuongHieu') IS NULL
   OR COL_LENGTH(N'dbo.SanPham', N'DonViTinh') IS NULL
   OR COL_LENGTH(N'dbo.SanPham', N'NgayTao') IS NULL
   OR COL_LENGTH(N'dbo.LoaiSanPham', N'ThuTu') IS NULL
   OR COL_LENGTH(N'dbo.TaiKhoan', N'CanDoiMatKhau') IS NULL
    THROW 51000, N'Thiếu cấu trúc CSDL V2. Hãy kiểm tra lỗi ở phần tạo và nâng cấp CSDL bên trên.', 1;

DECLARE @BayGio DATETIME2 = SYSDATETIME();
DECLARE @MocCu DATETIME2 = CONVERT(DATETIME2, '19000101', 112);
DECLARE @TienToV2 NVARCHAR(50) = N'Sản phẩm demo V2. ';
DECLARE @Loai TABLE
(
    Khoa VARCHAR(12) PRIMARY KEY, Ten NVARCHAR(100) UNIQUE, Cha VARCHAR(12) NULL,
    ThuTu INT NOT NULL, TenCu NVARCHAR(100) NULL, ChaCu NVARCHAR(100) NULL, Ma INT NULL
);
INSERT @Loai (Khoa, Ten, Cha, ThuTu, TenCu, ChaCu) VALUES
    ('BUT', N'Bút viết', NULL, 10, NULL, NULL),
    ('BI', N'Bút bi và bút gel', N'BUT', 10, NULL, NULL),
    ('CHI', N'Bút chì và bút máy', N'BUT', 20, NULL, NULL),
    ('LONG', N'Bút lông và bút đánh dấu', N'BUT', 30, NULL, NULL),
    ('PK', N'Phụ kiện viết', N'BUT', 40, NULL, N'Bút viết'),
    ('VO', N'Vở và sổ', NULL, 20, N'Sổ và tập', NULL),
    ('TAP', N'Tập học sinh', N'VO', 10, NULL, NULL),
    ('SO', N'Sổ tay và sổ lò xo', N'VO', 20, NULL, NULL),
    ('PLAN', N'Sổ kế hoạch', N'VO', 30, NULL, NULL),
    ('SOVP', N'Sổ nghiệp vụ', N'VO', 40, NULL, NULL),
    ('GIAY', N'Giấy', NULL, 30, N'Giấy in', NULL),
    ('IN', N'Giấy in và photocopy', N'GIAY', 10, NULL, NULL),
    ('NOTE', N'Giấy ghi chú', N'GIAY', 20, NULL, N'Giấy'),
    ('BIA', N'Giấy bìa và giấy màu', N'GIAY', 30, NULL, NULL),
    ('CHUYEN', N'Giấy chuyên dụng', N'GIAY', 40, NULL, NULL),
    ('HS', N'Dụng cụ học sinh và mỹ thuật', NULL, 40, NULL, NULL),
    ('THUOC', N'Thước và dụng cụ hình học', N'HS', 10, NULL, NULL),
    ('MAU', N'Bút màu và màu vẽ', N'HS', 20, NULL, NULL),
    ('VE', N'Giấy vẽ và cọ vẽ', N'HS', 30, NULL, NULL),
    ('HOPBUT', N'Hộp bút và đồ dùng học sinh', N'HS', 40, NULL, NULL),
    ('VP', N'Dụng cụ văn phòng', NULL, 50, NULL, NULL),
    ('GHIM', N'Bấm kim và kẹp giấy', N'VP', 10, NULL, NULL),
    ('CAT', N'Kéo và dao rọc giấy', N'VP', 20, NULL, NULL),
    ('DAN', N'Băng keo và keo dán', N'VP', 30, NULL, NULL),
    ('MAY', N'Máy tính và dụng cụ để bàn', N'VP', 40, NULL, NULL),
    ('LUU', N'Hồ sơ và lưu trữ', NULL, 60, NULL, N'Dụng cụ văn phòng'),
    ('CONG', N'Bìa còng và bìa nhẫn', N'LUU', 10, NULL, NULL),
    ('TUI', N'Bìa lá và túi hồ sơ', N'LUU', 20, NULL, NULL),
    ('KY', N'Bìa trình ký', N'LUU', 30, NULL, NULL),
    ('KHAY', N'Khay và hộp tài liệu', N'LUU', 40, NULL, NULL),
    ('TB', N'Thiết bị bảng và trường học', NULL, 70, NULL, NULL),
    ('BANG', N'Bảng viết và bảng ghim', N'TB', 10, NULL, NULL),
    ('LAU', N'Khăn lau và dụng cụ vệ sinh bảng', N'TB', 20, NULL, NULL),
    ('NAM', N'Nam châm và phụ kiện bảng', N'TB', 30, NULL, NULL),
    ('LOP', N'Học cụ trong lớp', N'TB', 40, NULL, NULL);

DECLARE @Hang TABLE
(
    Khoa INT PRIMARY KEY, KhoaLoai VARCHAR(12) NOT NULL, Ten NVARCHAR(200) UNIQUE,
    ThuongHieu NVARCHAR(100) NULL, DonVi NVARCHAR(30) NOT NULL, Gia DECIMAL(18,2) NOT NULL,
    Ton INT NOT NULL, MoTa NVARCHAR(500) NULL, GocCuDemo NVARCHAR(200) NULL
);
INSERT @Hang (Khoa, KhoaLoai, Ten, ThuongHieu, DonVi, Gia, Ton, MoTa, GocCuDemo) VALUES
    (1, 'BI', N'Bút bi bấm', NULL, N'Cây', 6500, 0, NULL, N'Bút bi bấm'),
    (2, 'BI', N'Bút gel thân nhám', NULL, N'Cây', 11000, 0, NULL, N'Bút gel thân nhám'),
    (3, 'CHI', N'Bút chì gỗ thân lục giác', NULL, N'Cây', 5500, 0, NULL, N'Bút chì gỗ thân lục giác'),
    (4, 'LONG', N'Bút lông bảng xóa khô', NULL, N'Cây', 12000, 0, NULL, N'Bút lông bảng xóa khô'),
    (5, 'SO', N'Sổ lò xo giấy kẻ ngang', NULL, N'Cuốn', 20000, 0, NULL, N'Sổ lò xo giấy kẻ ngang'),
    (6, 'TAP', N'Vở ô ly gáy ghim', NULL, N'Cuốn', 8000, 0, NULL, N'Vở ô ly gáy ghim'),
    (7, 'SO', N'Sổ chấm bi bìa cứng', NULL, N'Cuốn', 38000, 0, NULL, N'Sổ chấm bi bìa cứng'),
    (8, 'PLAN', N'Sổ kế hoạch không ngày', NULL, N'Cuốn', 34000, 0, NULL, N'Sổ kế hoạch không ngày'),
    (9, 'IN', N'Giấy photocopy trắng', NULL, N'Ream', 28000, 0, NULL, N'Giấy photocopy trắng'),
    (10, 'BIA', N'Giấy bìa màu in laser', NULL, N'Gói', 18000, 0, NULL, N'Giấy bìa màu in laser'),
    (11, 'CHUYEN', N'Giấy ảnh bóng một mặt', NULL, N'Gói', 24000, 0, NULL, N'Giấy ảnh bóng một mặt'),
    (12, 'CHUYEN', N'Giấy decal in nhãn', NULL, N'Gói', 23000, 0, NULL, N'Giấy decal khổ A4'),
    (13, 'CAT', N'Kéo văn phòng tay cầm mềm', NULL, N'Cái', 17000, 0, NULL, N'Kéo văn phòng tay cầm mềm'),
    (14, 'GHIM', N'Bấm kim văn phòng', NULL, N'Cái', 21000, 0, NULL, N'Bấm kim văn phòng'),
    (15, 'DAN', N'Băng keo trong', NULL, N'Cuộn', 4500, 0, NULL, N'Băng keo trong'),
    (16, 'THUOC', N'Thước kẻ trong có chia milimét', NULL, N'Cái', 4000, 0, NULL, N'Thước kẻ trong có chia milimét'),
    (17, 'NOTE', N'Giấy ghi chú tự dính vuông', NULL, N'Xấp', 7500, 0, NULL, N'Giấy ghi chú tự dính vuông'),
    (18, 'NOTE', N'Thẻ phân trang tự dính', NULL, N'Gói', 8000, 0, NULL, N'Thẻ phân trang tự dính'),
    (19, 'NOTE', N'Giấy ghi chú trong mờ', NULL, N'Xấp', 11500, 0, NULL, N'Giấy ghi chú trong mờ'),
    (20, 'NOTE', N'Giấy ghi việc tự dính', NULL, N'Xấp', 12500, 0, NULL, N'Giấy ghi việc tự dính'),
    (21, 'TUI', N'Bìa lá nhựa PP', NULL, N'Cái', 4500, 0, NULL, N'Bìa lá nhựa PP'),
    (22, 'CONG', N'Bìa còng gáy rộng', NULL, N'Cái', 35000, 0, NULL, N'Bìa còng gáy rộng'),
    (23, 'TUI', N'Túi hồ sơ khóa kéo', NULL, N'Cái', 12000, 0, NULL, N'Túi hồ sơ khóa kéo'),
    (24, 'KHAY', N'Khay lưu hồ sơ', NULL, N'Cái', 39000, 0, NULL, N'Khay lưu hồ sơ'),
    (25, 'PK', N'Ruột bút gel thay thế', NULL, N'Cây', 4800, 0, NULL, N'Ruột bút gel thay thế'),
    (26, 'PK', N'Ngòi chì kim', NULL, N'Hộp', 6200, 0, NULL, N'Ngòi chì kim hộp 20 ngòi'),
    (27, 'PK', N'Tẩy chì không bụi', NULL, N'Cái', 4200, 0, NULL, N'Tẩy chì không bụi'),
    (28, 'HOPBUT', N'Hộp bút kéo khóa', NULL, N'Cái', 18000, 0, NULL, N'Hộp bút kéo khóa'),
    (29, 'BI', N'Bút gel SG-2600', N'Hồng Hà', N'Cây', 7000, 0, N'Bút gel ghi chép, nét 0,7 mm.', NULL),
    (30, 'BI', N'Bút bi nắp đậy', NULL, N'Cây', 5000, 0, N'Bút bi cho ghi chép hằng ngày.', NULL),
    (31, 'CHI', N'Bút máy luyện chữ', NULL, N'Cây', 85000, 0, N'Bút máy dùng ống mực hoặc bình hút.', NULL),
    (32, 'CHI', N'Bút chì bấm có tẩy', NULL, N'Cây', 18000, 0, N'Bút chì kim có tẩy ở đuôi và kẹp cài.', NULL),
    (33, 'LONG', N'Bút đánh dấu', NULL, N'Cây', 16000, 0, N'Dạ quang đầu vát để đánh dấu sách vở.', NULL),
    (34, 'LONG', N'Bút lông kim đi nét', NULL, N'Cây', 22000, 0, N'Dùng đi nét kỹ thuật và minh họa.', NULL),
    (35, 'TAP', N'Tập học sinh Bé Ngoan', N'Thuận Tiến', N'Cuốn', 9000, 0, N'Tập ô ly dùng trong lớp học.', NULL),
    (36, 'TAP', N'Tập học sinh kẻ ngang', NULL, N'Cuốn', 14000, 0, N'Vở học sinh kẻ dòng, gáy ghim.', NULL),
    (37, 'SO', N'Sổ tay bìa cứng', NULL, N'Cuốn', 35000, 0, N'Sổ kẻ ngang bìa cứng.', NULL),
    (38, 'PLAN', N'Sổ planner tuần', NULL, N'Cuốn', 68000, 62, N'Sổ kế hoạch tuần khổ A5, mỗi tuần một trang đôi.', NULL),
    (39, 'SOVP', N'Sổ tổng hợp B5 dòng 4671', N'Hồng Hà', N'Cuốn', 90000, 69, N'Sổ ghi chép nghiệp vụ, 600 trang.', NULL),
    (40, 'SOVP', N'Sổ bàn giao ca', NULL, N'Cuốn', 46000, 76, N'Biểu mẫu bàn giao ca và ghi nhận công việc.', NULL),
    (41, 'IN', N'Giấy in Delus', N'Hồng Hà', N'Ream', 40000, 0, N'Giấy in văn phòng dòng Delus.', NULL),
    (42, 'BIA', N'Giấy thủ công pastel', NULL, N'Gói', 42000, 0, N'Giấy màu dùng gấp giấy, cắt dán và làm thiệp.', NULL),
    (43, 'CHUYEN', N'Giấy in nhiệt cuộn', NULL, N'Cuộn', 9500, 0, N'Dùng cho máy in hóa đơn tương thích.', NULL),
    (44, 'THUOC', N'Thước nhôm', NULL, N'Cái', 26000, 0, N'Thước nhôm thẳng có vạch milimét.', NULL),
    (45, 'THUOC', N'Bộ compa và ê ke', NULL, N'Bộ', 28500, 54, N'Bộ học hình học gồm compa, ê ke và thước đo góc.', NULL),
    (46, 'MAU', N'Bút chì màu Colokit', N'Thiên Long', N'Hộp', 38000, 0, N'Bút chì màu cho tô vẽ và phối sắc.', NULL),
    (47, 'MAU', N'Màu nước bánh', NULL, N'Hộp', 39000, 0, N'Màu nước dạng bánh có khay pha.', NULL),
    (48, 'MAU', N'Sáp dầu Colokit', N'Thiên Long', N'Hộp', 32000, 0, N'Sáp dầu dành cho bài tô vẽ.', NULL),
    (49, 'VE', N'Tập giấy vẽ màu nước', NULL, N'Tập', 35000, 0, N'Giấy bề mặt nhám nhẹ cho màu nước.', NULL),
    (50, 'VE', N'Cọ vẽ đầu tròn', NULL, N'Cây', 8500, 0, N'Cọ đầu tròn dùng cho vẽ nét và tô mảng.', NULL),
    (51, 'HOPBUT', N'Nhãn vở tự dính', NULL, N'Gói', 8000, 39, N'Nhãn có dòng ghi họ tên, lớp và môn học.', NULL),
    (52, 'GHIM', N'Kẹp giấy', NULL, N'Hộp', 15000, 46, N'Hộp kẹp giấy kim loại dùng cho xấp tài liệu mỏng.', NULL),
    (53, 'BI', N'Bút gel có đệm cầm', NULL, N'Cây', 12000, 0, N'Bút gel thân có đệm cầm tay.', NULL),
    (54, 'CAT', N'Dao rọc giấy khóa trượt', NULL, N'Cái', 14500, 0, N'Dao có khóa giữ lưỡi và tay cầm chống trượt.', NULL),
    (55, 'DAN', N'Keo khô dạng thỏi', NULL, N'Cây', 9500, 0, N'Hồ dán dạng thỏi dùng cho giấy.', NULL),
    (56, 'DAN', N'Băng keo hai mặt Angel', N'Angel', N'Cuộn', 8500, 0, N'Băng keo hai mặt cho cắt dán và đóng gói nhẹ.', NULL),
    (57, 'MAY', N'Máy tính để bàn', NULL, N'Cái', 189000, 24, N'Máy 12 chữ số cho phép tính văn phòng.', NULL),
    (59, 'CONG', N'Bìa nhẫn', NULL, N'Cái', 43000, 0, N'Bìa chứa tài liệu đã đục lỗ.', NULL),
    (60, 'TUI', N'Túi hồ sơ khuy bấm', NULL, N'Cái', 7500, 0, N'Túi nhựa đóng bằng khuy bấm.', NULL),
    (61, 'KY', N'Bìa trình ký', NULL, N'Cái', 38000, 0, N'Bìa có kẹp giữ giấy.', NULL),
    (63, 'KHAY', N'Hộp lưu chứng từ', NULL, N'Cái', 49000, 0, N'Hộp có nắp và ô viết nhãn.', NULL),
    (64, 'BANG', N'Bảng trắng từ tính', NULL, N'Cái', 125000, 0, N'Mặt bảng viết bằng bút lông bảng và gắn nam châm.', NULL),
    (65, 'BANG', N'Bảng ghim nỉ', NULL, N'Cái', 169000, 0, N'Bảng thông báo ghim giấy, có khung.', NULL),
    (66, 'BANG', N'Bảng học sinh hai mặt B-06', N'Win', N'Cái', 23000, 30, N'Bảng con hai mặt dùng trong giờ tập viết.', NULL),
    (68, 'LAU', N'Dụng cụ lau bảng có nam châm', NULL, N'Cái', 24000, 44, N'Đế lau nỉ có thể gắn lên bảng từ.', NULL),
    (69, 'NAM', N'Nam châm đính bảng', NULL, N'Bộ', 24000, 0, N'Bộ nam châm để gắn giấy lên bảng từ.', NULL),
    (70, 'NAM', N'Ghim bảng đầu nhựa', NULL, N'Hộp', 14500, 58, N'Hộp ghim đầu nhựa dùng cho bảng nỉ và bảng bần.', NULL),
    (71, 'LOP', N'Phấn viết bảng không bụi', NULL, N'Hộp', 13500, 0, N'Phấn lớp học cho bảng viết phấn.', NULL),
    (72, 'LOP', N'Bộ chữ cái nam châm', NULL, N'Bộ', 59000, 72, N'Bộ chữ cái dùng trong hoạt động học đọc.', NULL),
    (73, 'LOP', N'Thẻ số học đếm', NULL, N'Bộ', 42000, 79, N'Thẻ chữ số dùng trong bài học đếm.', NULL);

DECLARE @TuyChon TABLE
(
    KhoaHang INT NOT NULL, Ten NVARCHAR(100) NOT NULL, Gia DECIMAL(18,2) NOT NULL,
    Ton INT NOT NULL, TenCuDemo NVARCHAR(100) NULL,
    PRIMARY KEY (KhoaHang, Ten)
);
INSERT @TuyChon (KhoaHang, Ten, Gia, Ton, TenCuDemo) VALUES
    (1, N'0,5 mm xanh', 6500, 31, N'0,5 mm xanh'),
    (1, N'0,5 mm đen', 6500, 44, N'0,5 mm đen'),
    (1, N'0,5 mm đỏ', 6500, 57, N'0,5 mm đỏ'),
    (1, N'0,7 mm xanh', 6500, 70, N'0,7 mm xanh'),
    (1, N'0,7 mm đen', 6500, 26, N'0,7 mm đen'),
    (1, N'0,7 mm đỏ', 6500, 39, N'0,7 mm đỏ'),
    (1, N'1,0 mm xanh', 6500, 52, N'1,0 mm xanh'),
    (1, N'1,0 mm đen', 6500, 65, N'1,0 mm đen'),
    (2, N'0,38 mm xanh', 11000, 38, N'0,38 mm xanh'),
    (2, N'0,38 mm đen', 11000, 51, N'0,38 mm đen'),
    (2, N'0,5 mm xanh', 11000, 64, N'0,5 mm xanh'),
    (2, N'0,5 mm đen', 11000, 77, N'0,5 mm đen'),
    (2, N'0,5 mm tím', 11000, 33, N'0,5 mm tím'),
    (2, N'0,7 mm xanh', 11000, 46, N'0,7 mm xanh'),
    (2, N'0,7 mm đen', 11000, 59, N'0,7 mm đen'),
    (2, N'0,7 mm đỏ', 11000, 72, N'0,7 mm đỏ'),
    (3, N'2H', 5500, 45, N'2H'),
    (3, N'H', 6000, 58, N'H'),
    (3, N'F', 6500, 71, N'F'),
    (3, N'HB', 7000, 27, N'HB'),
    (3, N'B', 7500, 40, N'B'),
    (3, N'2B', 8000, 53, N'2B'),
    (3, N'4B', 8500, 66, N'4B'),
    (3, N'6B', 9000, 79, N'6B'),
    (4, N'Đầu tròn xanh', 12000, 52, N'đầu tròn xanh'),
    (4, N'Đầu tròn đen', 12000, 65, N'đầu tròn đen'),
    (4, N'Đầu tròn đỏ', 12000, 78, N'đầu tròn đỏ'),
    (4, N'Đầu tròn tím', 12000, 34, N'đầu tròn tím'),
    (4, N'Đầu vát xanh', 12000, 47, N'đầu vát xanh'),
    (4, N'Đầu vát đen', 12000, 60, N'đầu vát đen'),
    (4, N'Đầu vát đỏ', 12000, 73, N'đầu vát đỏ'),
    (4, N'Đầu vát cam', 12000, 29, N'đầu vát cam'),
    (5, N'A6 80 trang', 20000, 59, N'A6 80 trang'),
    (5, N'A6 120 trang', 21500, 72, N'A6 120 trang'),
    (5, N'A5 80 trang', 23000, 28, N'A5 80 trang'),
    (5, N'A5 120 trang', 24500, 41, N'A5 120 trang'),
    (5, N'A5 160 trang', 26000, 54, N'A5 160 trang'),
    (5, N'B5 120 trang', 27500, 67, N'B5 120 trang'),
    (5, N'B5 160 trang', 29000, 80, N'B5 160 trang'),
    (5, N'A4 200 trang', 30500, 36, N'A4 200 trang'),
    (6, N'48 trang xanh', 8000, 66, N'48 trang xanh'),
    (6, N'48 trang hồng', 9000, 79, N'48 trang hồng'),
    (6, N'80 trang xanh', 10000, 35, N'80 trang xanh'),
    (6, N'80 trang vàng', 11000, 48, N'80 trang vàng'),
    (6, N'96 trang xanh', 12000, 61, N'96 trang xanh'),
    (6, N'96 trang tím', 13000, 74, N'96 trang tím'),
    (6, N'120 trang đỏ', 14000, 30, N'120 trang đỏ'),
    (6, N'120 trang xanh', 15000, 43, N'120 trang xanh'),
    (7, N'A6 kem', 38000, 73, N'A6 kem'),
    (7, N'A6 xanh rêu', 41000, 3, N'A6 xanh rêu'),
    (7, N'A5 kem', 44000, 42, N'A5 kem'),
    (7, N'A5 đen', 47000, 55, N'A5 đen'),
    (7, N'A5 xanh navy', 50000, 68, N'A5 xanh navy'),
    (7, N'B5 nâu', 53000, 24, N'B5 nâu'),
    (7, N'B5 đen', 56000, 37, N'B5 đen'),
    (7, N'B5 tím', 59000, 50, N'B5 tím'),
    (8, N'Tuần A6 xanh', 34000, 80, N'tuần A6 xanh'),
    (8, N'Tuần A6 hồng', 37000, 36, N'tuần A6 hồng'),
    (8, N'Tuần A5 kem', 40000, 49, N'tuần A5 kem'),
    (8, N'Tuần A5 nâu', 43000, 62, N'tuần A5 nâu'),
    (8, N'Tháng A5 xanh', 46000, 75, N'tháng A5 xanh'),
    (8, N'Tháng A5 tím', 49000, 31, N'tháng A5 tím'),
    (8, N'Tháng B5 kem', 52000, 44, N'tháng B5 kem'),
    (8, N'Tháng B5 xám', 55000, 57, N'tháng B5 xám'),
    (9, N'A5 70 gsm 250 tờ', 28000, 30, N'A5 70 gsm 250 tờ'),
    (9, N'A5 80 gsm 250 tờ', 33000, 43, N'A5 80 gsm 250 tờ'),
    (9, N'A4 70 gsm 250 tờ', 44000, 56, N'A4 70 gsm 250 tờ'),
    (9, N'A4 80 gsm 250 tờ', 52000, 69, N'A4 80 gsm 250 tờ'),
    (9, N'A4 70 gsm 500 tờ', 79000, 25, N'A4 70 gsm 500 tờ'),
    (9, N'A4 80 gsm 500 tờ', 92000, 38, N'A4 80 gsm 500 tờ'),
    (9, N'A3 70 gsm 500 tờ', 178000, 51, N'A3 70 gsm 500 tờ'),
    (9, N'A3 80 gsm 500 tờ', 196000, 64, N'A3 80 gsm 500 tờ'),
    (10, N'A4 hồng 50 tờ', 18000, 37, N'A4 hồng 50 tờ'),
    (10, N'A4 xanh 50 tờ', 19500, 50, N'A4 xanh 50 tờ'),
    (10, N'A4 vàng 50 tờ', 21000, 63, N'A4 vàng 50 tờ'),
    (10, N'A4 kem 50 tờ', 22500, 76, N'A4 kem 50 tờ'),
    (10, N'A4 trắng 100 tờ', 24000, 32, N'A4 trắng 100 tờ'),
    (10, N'A4 xám 100 tờ', 25500, 45, N'A4 xám 100 tờ'),
    (10, N'A3 kem 100 tờ', 27000, 58, N'A3 kem 100 tờ'),
    (10, N'A3 trắng 100 tờ', 28500, 71, N'A3 trắng 100 tờ'),
    (11, N'10×15 cm 20 tờ', 24000, 44, N'10×15 cm 20 tờ'),
    (11, N'10×15 cm 50 tờ', 26000, 57, N'10×15 cm 50 tờ'),
    (11, N'13×18 cm 20 tờ', 28000, 70, N'13×18 cm 20 tờ'),
    (11, N'13×18 cm 50 tờ', 30000, 26, N'13×18 cm 50 tờ'),
    (11, N'A4 180 gsm 20 tờ', 32000, 39, N'A4 180 gsm 20 tờ'),
    (11, N'A4 200 gsm 20 tờ', 34000, 52, N'A4 200 gsm 20 tờ'),
    (11, N'A4 230 gsm 50 tờ', 36000, 65, N'A4 230 gsm 50 tờ'),
    (11, N'A3 230 gsm 50 tờ', 38000, 78, N'A3 230 gsm 50 tờ'),
    (12, N'Trắng mờ 10 tờ', 23000, 51, N'trắng mờ 10 tờ'),
    (12, N'Trắng bóng 10 tờ', 25000, 64, N'trắng bóng 10 tờ'),
    (12, N'Trong 10 tờ', 27000, 77, N'trong 10 tờ'),
    (12, N'Kraft 10 tờ', 29000, 33, N'kraft 10 tờ'),
    (12, N'Trắng mờ 25 tờ', 31000, 46, N'trắng mờ 25 tờ'),
    (12, N'Trắng bóng 25 tờ', 33000, 59, N'trắng bóng 25 tờ'),
    (12, N'Trong 25 tờ', 35000, 72, N'trong 25 tờ'),
    (12, N'Kraft 25 tờ', 37000, 28, N'kraft 25 tờ'),
    (13, N'13 cm đen', 17000, 58, N'13 cm đen'),
    (13, N'13 cm xanh', 18500, 71, N'13 cm xanh'),
    (13, N'15 cm đen', 20000, 27, N'15 cm đen'),
    (13, N'15 cm cam', 21500, 40, N'15 cm cam'),
    (13, N'17 cm xanh', 23000, 53, N'17 cm xanh'),
    (13, N'17 cm xám', 24500, 66, N'17 cm xám'),
    (13, N'20 cm xanh', 26000, 79, N'20 cm xanh'),
    (13, N'20 cm đỏ', 27500, 35, N'20 cm đỏ'),
    (14, N'Số 10 xanh', 21000, 65, N'số 10 xanh'),
    (14, N'Số 10 hồng', 23000, 3, N'số 10 hồng'),
    (14, N'Số 10 đen', 25000, 34, N'số 10 đen'),
    (14, N'24/6 xanh', 27000, 47, N'24/6 xanh'),
    (14, N'24/6 đen', 29000, 60, N'24/6 đen'),
    (14, N'24/6 xám', 31000, 73, N'24/6 xám'),
    (14, N'26/6 xanh', 33000, 29, N'26/6 xanh'),
    (14, N'26/6 đen', 35000, 42, N'26/6 đen'),
    (15, N'12 mm × 12 m', 4500, 72, N'12 mm × 12 m'),
    (15, N'12 mm × 25 m', 6000, 28, N'12 mm × 25 m'),
    (15, N'18 mm × 18 m', 6500, 41, N'18 mm × 18 m'),
    (15, N'18 mm × 30 m', 8000, 54, N'18 mm × 30 m'),
    (15, N'24 mm × 25 m', 9000, 67, N'24 mm × 25 m'),
    (15, N'36 mm × 40 m', 15000, 80, N'36 mm × 40 m'),
    (15, N'48 mm × 45 m', 22000, 36, N'48 mm × 45 m'),
    (15, N'48 mm × 60 m', 28000, 49, N'48 mm × 60 m'),
    (16, N'15 cm trong', 4000, 79, N'15 cm trong'),
    (16, N'15 cm xanh', 4500, 35, N'15 cm xanh'),
    (16, N'20 cm trong', 5000, 48, N'20 cm trong'),
    (16, N'20 cm hồng', 5500, 61, N'20 cm hồng'),
    (16, N'30 cm trong', 6000, 74, N'30 cm trong'),
    (16, N'30 cm xanh', 6500, 30, N'30 cm xanh'),
    (16, N'40 cm trong', 7000, 43, N'40 cm trong'),
    (16, N'50 cm trong', 7500, 56, N'50 cm trong'),
    (17, N'51 mm vàng', 7500, 29, N'51 mm vàng'),
    (17, N'51 mm xanh', 8500, 42, N'51 mm xanh'),
    (17, N'51 mm hồng', 9500, 55, N'51 mm hồng'),
    (17, N'76 mm vàng', 10500, 68, N'76 mm vàng'),
    (17, N'76 mm xanh', 11500, 24, N'76 mm xanh'),
    (17, N'76 mm hồng', 12500, 37, N'76 mm hồng'),
    (17, N'76 mm tím', 13500, 50, N'76 mm tím'),
    (17, N'101 mm vàng', 14500, 63, N'101 mm vàng'),
    (18, N'4 màu trong', 8000, 36, N'4 màu trong'),
    (18, N'4 màu neon', 9000, 49, N'4 màu neon'),
    (18, N'4 màu lạnh', 10000, 62, N'4 màu lạnh'),
    (18, N'5 màu pastel', 11000, 75, N'5 màu pastel'),
    (18, N'5 màu neon', 12000, 31, N'5 màu neon'),
    (18, N'5 màu trong', 13000, 44, N'5 màu trong'),
    (18, N'6 màu pastel', 14000, 57, N'6 màu pastel'),
    (18, N'8 màu neon', 15000, 70, N'8 màu neon'),
    (19, N'50×50 mm trong', 11500, 43, N'50×50 mm trong'),
    (19, N'50×50 mm xanh', 12500, 56, N'50×50 mm xanh'),
    (19, N'50×50 mm hồng', 13500, 69, N'50×50 mm hồng'),
    (19, N'76×76 mm trong', 14500, 25, N'76×76 mm trong'),
    (19, N'76×76 mm xanh', 15500, 38, N'76×76 mm xanh'),
    (19, N'76×76 mm hồng', 16500, 51, N'76×76 mm hồng'),
    (19, N'76×101 mm vàng', 17500, 64, N'76×101 mm vàng'),
    (19, N'76×101 mm tím', 18500, 77, N'76×101 mm tím'),
    (20, N'Việc hôm nay xanh', 12500, 50, N'việc hôm nay xanh'),
    (20, N'Việc hôm nay hồng', 13500, 63, N'việc hôm nay hồng'),
    (20, N'Việc hôm nay vàng', 14500, 76, N'việc hôm nay vàng'),
    (20, N'Ưu tiên xanh', 15500, 32, N'ưu tiên xanh'),
    (20, N'Ưu tiên tím', 16500, 45, N'ưu tiên tím'),
    (20, N'Lịch tuần kem', 17500, 58, N'lịch tuần kem'),
    (20, N'Lịch tuần xanh', 18500, 71, N'lịch tuần xanh'),
    (20, N'Lịch tuần hồng', 19500, 27, N'lịch tuần hồng'),
    (21, N'A5 trong', 3000, 57, N'A5 trong'),
    (21, N'A5 xanh', 3500, 3, N'A5 xanh'),
    (21, N'A5 hồng', 3500, 26, N'A5 hồng'),
    (21, N'A4 trong', 4500, 39, N'A4 trong'),
    (21, N'A4 xanh', 5000, 52, N'A4 xanh'),
    (21, N'A4 hồng', 5000, 65, N'A4 hồng'),
    (21, N'A4 vàng', 5000, 78, N'A4 vàng'),
    (21, N'A3 trong', 9500, 34, N'A3 trong'),
    (22, N'A4 3 cm đen', 35000, 64, N'A4 3 cm đen'),
    (22, N'A4 3 cm xanh', 35000, 77, N'A4 3 cm xanh'),
    (22, N'A4 5 cm đen', 42000, 33, N'A4 5 cm đen'),
    (22, N'A4 5 cm xám', 42000, 46, N'A4 5 cm xám'),
    (22, N'A4 7 cm xanh', 53000, 59, N'A4 7 cm xanh'),
    (22, N'A4 7 cm đen', 53000, 72, N'A4 7 cm đen'),
    (22, N'A4 9 cm đen', 65000, 28, N'A4 9 cm đen'),
    (22, N'A4 9 cm đỏ', 65000, 41, N'A4 9 cm đỏ'),
    (23, N'A6 xanh', 12000, 71, N'A6 xanh'),
    (23, N'A6 tím', 13000, 27, N'A6 tím'),
    (23, N'A5 trong', 14000, 40, N'A5 trong'),
    (23, N'A5 xanh', 15000, 53, N'A5 xanh'),
    (23, N'A4 trong', 16000, 66, N'A4 trong'),
    (23, N'A4 vàng', 17000, 79, N'A4 vàng'),
    (23, N'A4 xanh', 18000, 35, N'A4 xanh'),
    (23, N'A3 trong', 19000, 48, N'A3 trong'),
    (24, N'A4 đơn đen', 39000, 78, N'A4 đơn đen'),
    (24, N'A4 đơn xám', 39000, 34, N'A4 đơn xám'),
    (24, N'A4 đơn trắng', 39000, 47, N'A4 đơn trắng'),
    (24, N'A4 đơn xanh', 39000, 60, N'A4 đơn xanh'),
    (24, N'A4 đôi đen', 99000, 73, N'A4 đôi đen'),
    (24, N'A4 đôi xám', 99000, 29, N'A4 đôi xám'),
    (24, N'A4 ba tầng đen', 149000, 42, N'A4 ba tầng đen'),
    (24, N'A4 ba tầng trắng', 149000, 55, N'A4 ba tầng trắng'),
    (25, N'0,38 mm xanh', 4800, 28, N'0,38 mm xanh'),
    (25, N'0,38 mm đen', 4800, 41, N'0,38 mm đen'),
    (25, N'0,5 mm xanh', 4800, 54, N'0,5 mm xanh'),
    (25, N'0,5 mm đen', 4800, 67, N'0,5 mm đen'),
    (25, N'0,5 mm đỏ', 4800, 80, N'0,5 mm đỏ'),
    (25, N'0,5 mm tím', 4800, 36, N'0,5 mm tím'),
    (25, N'0,7 mm xanh', 4800, 49, N'0,7 mm xanh'),
    (25, N'0,7 mm đen', 4800, 62, N'0,7 mm đen'),
    (26, N'0,3 mm HB', 6200, 35, N'0,3 mm HB'),
    (26, N'0,3 mm 2B', 6700, 48, N'0,3 mm 2B'),
    (26, N'0,5 mm HB', 7200, 61, N'0,5 mm HB'),
    (26, N'0,5 mm B', 7700, 74, N'0,5 mm B'),
    (26, N'0,5 mm 2B', 8200, 30, N'0,5 mm 2B'),
    (26, N'0,7 mm HB', 8700, 43, N'0,7 mm HB'),
    (26, N'0,7 mm 2B', 9200, 56, N'0,7 mm 2B'),
    (26, N'0,9 mm HB', 9700, 69, N'0,9 mm HB'),
    (27, N'Nhỏ trắng', 4200, 42, N'nhỏ trắng'),
    (27, N'Nhỏ xanh', 4700, 55, N'nhỏ xanh'),
    (27, N'Nhỏ hồng', 5200, 68, N'nhỏ hồng'),
    (27, N'Vừa trắng', 5700, 24, N'vừa trắng'),
    (27, N'Vừa đen', 6200, 37, N'vừa đen'),
    (27, N'Vừa tím', 6700, 50, N'vừa tím'),
    (27, N'Lớn trắng', 7200, 63, N'lớn trắng'),
    (27, N'Lớn xanh', 7700, 76, N'lớn xanh'),
    (28, N'Vải đen', 18000, 49, N'vải đen'),
    (28, N'Vải xanh navy', 19500, 3, N'vải xanh navy'),
    (28, N'Vải xám', 21000, 75, N'vải xám'),
    (28, N'Vải tím', 22500, 31, N'vải tím'),
    (28, N'Nhựa trong xanh', 24000, 44, N'nhựa trong xanh'),
    (28, N'Nhựa trong hồng', 25500, 57, N'nhựa trong hồng'),
    (28, N'Hai ngăn đen', 27000, 70, N'hai ngăn đen'),
    (28, N'Hai ngăn xanh', 28500, 26, N'hai ngăn xanh'),
    (29, N'Mực xanh dương', 7000, 56, NULL),
    (29, N'Mực đen', 7000, 69, NULL),
    (29, N'Mực đỏ', 7000, 25, NULL),
    (30, N'Mực xanh', 5000, 63, NULL),
    (30, N'Mực đen', 5000, 76, NULL),
    (30, N'Mực đỏ', 5000, 32, NULL),
    (31, N'Nét thanh', 85000, 70, NULL),
    (31, N'Nét vừa', 91500, 26, NULL),
    (32, N'Ngòi 0,5 mm', 18000, 77, NULL),
    (32, N'Ngòi 0,7 mm', 19500, 33, NULL),
    (33, N'Vàng', 16000, 27, NULL),
    (33, N'Hồng', 17000, 40, NULL),
    (33, N'Xanh lá', 16000, 53, NULL),
    (33, N'Cam', 16000, 66, NULL),
    (34, N'0,1 mm đen', 22000, 34, NULL),
    (34, N'0,3 mm đen', 22000, 47, NULL),
    (34, N'0,5 mm đen', 22000, 60, NULL),
    (35, N'96 trang, 4 ô ly', 9000, 41, NULL),
    (36, N'80 trang', 14000, 48, NULL),
    (36, N'120 trang', 15500, 61, NULL),
    (36, N'200 trang', 17000, 74, NULL),
    (37, N'A6', 35000, 55, NULL),
    (37, N'A5', 38000, 68, NULL),
    (37, N'B5', 41000, 24, NULL),
    (41, N'A5 70 gsm', 40000, 26, NULL),
    (42, N'A4 phối màu', 42000, 33, NULL),
    (42, N'A3 phối màu', 45500, 3, NULL),
    (43, N'Khổ 57 mm', 9500, 24, NULL),
    (43, N'Khổ 80 mm', 10500, 0, NULL),
    (44, N'20 cm', 26000, 47, NULL),
    (44, N'30 cm', 28000, 60, NULL),
    (44, N'50 cm', 30000, 73, NULL),
    (46, N'12 màu', 38000, 61, NULL),
    (46, N'24 màu', 41000, 74, NULL),
    (46, N'36 màu', 44000, 30, NULL),
    (47, N'12 màu', 39000, 68, NULL),
    (47, N'18 màu', 42000, 24, NULL),
    (47, N'24 màu', 45000, 37, NULL),
    (48, N'12 màu', 32000, 75, NULL),
    (48, N'24 màu', 34500, 31, NULL),
    (49, N'A5', 35000, 25, NULL),
    (49, N'A4', 38000, 3, NULL),
    (49, N'A3', 41000, 51, NULL),
    (50, N'Số 2', 8500, 32, NULL),
    (50, N'Số 4', 9500, 45, NULL),
    (50, N'Số 8', 10500, 58, NULL),
    (50, N'Số 12', 11500, 71, NULL),
    (53, N'0,5 mm đen', 12000, 53, NULL),
    (53, N'0,5 mm xanh', 12000, 66, NULL),
    (54, N'Lưỡi 9 mm', 14500, 60, NULL),
    (54, N'Lưỡi 18 mm', 16000, 73, NULL),
    (55, N'8 g', 9500, 67, NULL),
    (55, N'15 g', 10500, 80, NULL),
    (55, N'25 g', 11500, 36, NULL),
    (56, N'Bản 12 mm', 8500, 74, NULL),
    (56, N'Bản 24 mm', 9500, 3, NULL),
    (59, N'A4 2 nhẫn', 43000, 38, NULL),
    (59, N'A4 4 nhẫn', 46500, 51, NULL),
    (60, N'A5', 7500, 45, NULL),
    (60, N'A4', 8500, 58, NULL),
    (60, N'A3', 9500, 71, NULL),
    (61, N'A5', 38000, 52, NULL),
    (61, N'A4', 41000, 65, NULL),
    (63, N'A5', 49000, 66, NULL),
    (63, N'A4', 53000, 3, NULL),
    (64, N'30 × 45 cm', 125000, 73, NULL),
    (64, N'45 × 60 cm', 195000, 29, NULL),
    (64, N'60 × 90 cm', 349000, 42, NULL),
    (65, N'40 × 60 cm', 169000, 80, NULL),
    (65, N'60 × 90 cm', 182000, 36, NULL),
    (69, N'6 viên tròn', 24000, 51, NULL),
    (69, N'12 viên tròn', 26000, 64, NULL),
    (71, N'Trắng', 13500, 65, NULL),
    (71, N'Nhiều màu', 13500, 78, NULL);

-- Tên cũ và câu đầu mô tả phải khớp. NULL ở KhoaHang nghĩa là chưa đủ dữ kiện về quy cách.
DECLARE @Cu TABLE
(
    Ten NVARCHAR(200) PRIMARY KEY, Loai NVARCHAR(100) NOT NULL, MoTaDau NVARCHAR(500) NOT NULL,
    KhoaHang INT NULL, TuyChon NVARCHAR(100) NULL
);
INSERT @Cu (Ten, Loai, MoTaDau, KhoaHang, TuyChon) VALUES
    (N'Bút bi xanh', N'Bút viết', N'Bút bi mực xanh, viết trơn.', 30, N'Mực xanh'),
    (N'Bút gel đen', N'Bút viết', N'Bút gel mực đen, nét đều.', 53, N'0,5 mm đen'),
    (N'Bút máy nét thanh', N'Bút viết', N'Bút máy ngòi nét thanh, viết chữ đẹp.', 31, N'Nét thanh'),
    (N'Bút chì bấm 0,5 mm', N'Bút viết', N'Bút chì bấm dùng ruột 0,5 mm.', 32, N'Ngòi 0,5 mm'),
    (N'Bút dạ bảng xanh', N'Bút viết', N'Bút viết bảng trắng mực xanh.', NULL, NULL),
    (N'Bút lông kim đen 0,3 mm', N'Bút viết', N'Bút lông kim mực đen, nét 0,3 mm.', 34, N'0,3 mm đen'),
    (N'Sổ tay A5', N'Sổ và tập', N'Sổ tay khổ A5, bìa cứng.', 37, N'A5'),
    (N'Sổ planner tuần A5', N'Sổ và tập', N'Sổ lên kế hoạch theo tuần, khổ A5.', 38, NULL),
    (N'Tập học sinh 120 trang', N'Sổ và tập', N'Tập học sinh 120 trang, kẻ ngang.', 36, N'120 trang'),
    (N'Sổ lò xo kẻ ngang A6', N'Sổ và tập', N'Sổ gáy lò xo khổ A6, bỏ vừa túi áo.', NULL, NULL),
    (N'Giấy in A4 80 gsm', N'Giấy in', N'Giấy in A4 định lượng 80 gsm.', 9, N'A4 80 gsm 500 tờ'),
    (N'Giấy A3 70 gsm', N'Giấy in', N'Giấy A3 định lượng 70 gsm.', 9, N'A3 70 gsm 500 tờ'),
    (N'Giấy màu A4 pastel', N'Giấy in', N'Giấy màu A4 tông pastel nhẹ.', 42, N'A4 phối màu'),
    (N'Giấy note vuông vàng', N'Giấy ghi chú', N'Giấy ghi chú màu vàng, keo dán nhẹ.', NULL, NULL),
    (N'Bộ giấy đánh dấu 5 màu', N'Giấy ghi chú', N'Bộ giấy đánh dấu trang gồm 5 màu.', NULL, NULL),
    (N'Giấy note trong suốt', N'Giấy ghi chú', N'Giấy ghi chú trong suốt, dán lên trang sách.', NULL, NULL),
    (N'Kẹp giấy', N'Dụng cụ văn phòng', N'Hộp kẹp giấy văn phòng.', 52, NULL),
    (N'Kéo văn phòng 17 cm', N'Dụng cụ văn phòng', N'Kéo văn phòng dài 17 cm.', NULL, NULL),
    (N'Băng keo trong 24 mm', N'Dụng cụ văn phòng', N'Băng keo trong bản rộng 24 mm.', NULL, NULL),
    (N'Thước nhôm 30 cm', N'Dụng cụ văn phòng', N'Thước nhôm dài 30 cm.', 44, N'30 cm'),
    (N'Dập ghim số 10', N'Dụng cụ văn phòng', N'Dập ghim dùng kim số 10.', NULL, NULL),
    (N'Máy tính để bàn 12 số', N'Dụng cụ văn phòng', N'Máy tính để bàn 12 chữ số.', 57, NULL),
    (N'Bìa còng 7 cm', N'Hồ sơ và lưu trữ', N'Bìa còng gáy 7 cm.', NULL, NULL),
    (N'Túi hồ sơ khuy bấm A4', N'Hồ sơ và lưu trữ', N'Túi hồ sơ nhựa khổ A4, đóng bằng khuy bấm.', 60, N'A4'),
    (N'Bìa trình ký A4', N'Hồ sơ và lưu trữ', N'Bìa trình ký khổ A4.', 61, N'A4'),
    (N'Khay hồ sơ ba tầng', N'Hồ sơ và lưu trữ', N'Khay đựng hồ sơ ba tầng.', NULL, NULL),
    (N'Gôm tẩy trắng', N'Phụ kiện viết', N'Gôm tẩy màu trắng.', NULL, NULL),
    (N'Ruột bút chì 0,5 mm', N'Phụ kiện viết', N'Ống ruột bút chì 0,5 mm.', NULL, NULL),
    (N'Bút đánh dấu', N'Bút viết', N'Bút dạ quang dùng để đánh dấu nội dung.', 33, NULL);

DECLARE @TaiKhoanMau TABLE
(
    Ten NVARCHAR(50) PRIMARY KEY, HoTen NVARCHAR(100) NOT NULL, MatKhauMaHoa NVARCHAR(255) NOT NULL, LaNhanVien BIT NOT NULL
);
INSERT @TaiKhoanMau (Ten, HoTen, MatKhauMaHoa, LaNhanVien) VALUES
    (N'khach01', N'Khách hàng mẫu 01', N'pbkdf2-sha256$600000$63LoZ7od2qvJbOOyYII03Q==$pDuGHUclbs7oRjXmnR1bfAxIbeZy+uEDVo90zqPPixQ=', 0),
    (N'khach02', N'Khách hàng mẫu 02', N'pbkdf2-sha256$600000$BvPuVORPkvbkSR2uijxWyg==$IP6DC5Q9h1xvxrgFVJs9jVv9Pg3OJeLd0+BUDok2dis=', 0),
    (N'nv_01', N'nv_01', N'pbkdf2-sha256$600000$XV9G/mGdE9btB2sZeVHTRg==$yQ7Z/NQJgPlSR8Aehn4HM26rVOs0xjvdqI8vf2QUgP0=', 1),
    (N'nv_02', N'nv_02', N'pbkdf2-sha256$600000$m1ehIbk76nO2RWUtnS8LTQ==$mx/st4ildeAJtzqoS+kK3b+DYoCMEIVePU2DGDm2Cq4=', 1),
    (N'nv_03', N'nv_03', N'pbkdf2-sha256$600000$AVGYMX5A0KU2mC8YTnaauw==$Vs8bRglXr5SxxKTFc3Mfb0s69AIypTEfK+e36pMomNE=', 1),
    (N'nv_04', N'nv_04', N'pbkdf2-sha256$600000$Qy22YMiND770Zl9x4NgzJg==$UqNPlGZ23iGyvgPNTnuV71mg+vsiCAND2N6x/P1ntZs=', 1),
    (N'nv_05', N'nv_05', N'pbkdf2-sha256$600000$f89Ubew4Tqbc5k1rAf/Smw==$jGMcqhL3XJ5gnzi+phioEA6vd1N+91A7e03ukY26syQ=', 1),
    (N'nv_06', N'nv_06', N'pbkdf2-sha256$600000$3qMLtrelzKMdhnerM/5MdA==$Y6sVWX6Y0jO1Vh6bBqOHL9Ve3+9IcLuW2RiytYJm80o=', 1),
    (N'nv_07', N'nv_07', N'pbkdf2-sha256$600000$C9i6mP3LdxrYvWa/qjEcgA==$QHJGYJPiNQtVftcjlcaZmSnkTeo2/nj3ZLtUw07Niu4=', 1),
    (N'nv_08', N'nv_08', N'pbkdf2-sha256$600000$d1nvF45S19E/D5NIkqW1eg==$AQrsxAOl5JlVXvjbwOGCCQTaW1n9V5cvDox8EQ1e8Wc=', 1),
    (N'nv_09', N'nv_09', N'pbkdf2-sha256$600000$nyI4iYlIrI+jMUrMYJbCPw==$pQYBlMxzq2Lu8lTgNsyZQdk6cu6qVSIDC3+zKQRthu8=', 1),
    (N'nv_10', N'nv_10', N'pbkdf2-sha256$600000$gZDGI7CPSSh8TLHt1xw7eQ==$0Pf/ycQEAMRrLV60geMZUZgm7h8CQQGfPumXnMcITJE=', 1);

-- Kiểm tra danh mục khai báo trước khi ghi bất kỳ dòng nào.
IF (SELECT COUNT(*) FROM @Loai WHERE Cha IS NULL) <> 7
   OR (SELECT COUNT(*) FROM @Loai WHERE Cha IS NOT NULL) <> 28
   OR (SELECT COUNT(*) FROM @Hang) <> 70
   OR EXISTS (SELECT 1 FROM @Loai c WHERE c.Cha IS NOT NULL AND NOT EXISTS (SELECT 1 FROM @Loai p WHERE p.Khoa = c.Cha AND p.Cha IS NULL))
   OR EXISTS (SELECT 1 FROM @Hang h WHERE NOT EXISTS (SELECT 1 FROM @Loai l WHERE l.Khoa = h.KhoaLoai AND l.Cha IS NOT NULL))
   OR EXISTS (SELECT 1 FROM @TuyChon t WHERE NOT EXISTS (SELECT 1 FROM @Hang h WHERE h.Khoa = t.KhoaHang AND h.Ton = 0))
   OR EXISTS (SELECT 1 FROM @Cu c WHERE c.TuyChon IS NOT NULL AND NOT EXISTS
       (SELECT 1 FROM @TuyChon t WHERE t.KhoaHang = c.KhoaHang AND t.Ten = c.TuyChon))
    THROW 51001, N'Khai báo danh mục hoặc tùy chọn v2 chưa hợp lệ.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @KhoTrong BIT = CASE WHEN EXISTS (SELECT 1 FROM dbo.SanPham) THEN 0 ELSE 1 END;
    DECLARE @CoDon BIT = CASE WHEN EXISTS (SELECT 1 FROM dbo.DonHang) THEN 1 ELSE 0 END;
    DECLARE @CanRaSoat TABLE (MaSanPham INT NOT NULL, LyDo NVARCHAR(220) NOT NULL);
    DECLARE @LoaiCu TABLE (MaLoai INT PRIMARY KEY, TenLoai NVARCHAR(100) NOT NULL);
    INSERT @LoaiCu SELECT MaLoai, TenLoai FROM dbo.LoaiSanPham;

    -- Đổi tên hai nhóm v1 tại chỗ khi tên mới chưa có, giữ liên kết qua MaLoai.
    UPDATE l SET TenLoai = c.Ten, ThuTu = CASE WHEN l.ThuTu = 0 THEN c.ThuTu ELSE l.ThuTu END
    FROM dbo.LoaiSanPham l JOIN @Loai c ON c.TenCu = l.TenLoai
    WHERE l.MaLoaiCha IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.LoaiSanPham d WHERE d.TenLoai = c.Ten);

    -- Hồ sơ và lưu trữ là nhóm gốc trong v2; chỉ chuyển nếu cha đang là nhóm v1.
    UPDATE l SET MaLoaiCha = NULL, ThuTu = c.ThuTu
    FROM dbo.LoaiSanPham l JOIN @Loai c ON c.Ten = l.TenLoai AND c.Cha IS NULL
    JOIN dbo.LoaiSanPham cha ON cha.MaLoai = l.MaLoaiCha AND cha.TenLoai = c.ChaCu;

    INSERT dbo.LoaiSanPham (TenLoai, ThuTu)
    SELECT c.Ten, c.ThuTu FROM @Loai c
    WHERE c.Cha IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.LoaiSanPham l WHERE l.TenLoai = c.Ten);

    UPDATE c SET Ma = l.MaLoai
    FROM @Loai c JOIN dbo.LoaiSanPham l ON l.TenLoai = c.Ten AND l.MaLoaiCha IS NULL
    WHERE c.Cha IS NULL;

    INSERT dbo.LoaiSanPham (TenLoai, MaLoaiCha, ThuTu)
    SELECT c.Ten, p.Ma, c.ThuTu FROM @Loai c JOIN @Loai p ON p.Khoa = c.Cha
    WHERE p.Ma IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.LoaiSanPham l WHERE l.TenLoai = c.Ten);

    UPDATE c SET Ma = l.MaLoai
    FROM @Loai c JOIN @Loai p ON p.Khoa = c.Cha
    JOIN dbo.LoaiSanPham l ON l.TenLoai = c.Ten AND l.MaLoaiCha = p.Ma;

    IF EXISTS (SELECT 1 FROM @Loai WHERE Ma IS NULL)
        THROW 51002, N'Tên danh mục v2 đang nằm trong nhóm khác. Kiểm tra cây danh mục trước khi nhập.', 1;

    UPDATE l SET ThuTu = c.ThuTu
    FROM dbo.LoaiSanPham l JOIN @Loai c ON c.Ma = l.MaLoai WHERE l.ThuTu = 0;

    DECLARE @V1 TABLE (MaSanPham INT PRIMARY KEY, KhoaHang INT NULL, TuyChon NVARCHAR(100) NULL);
    INSERT @V1
    SELECT p.MaSanPham, c.KhoaHang, c.TuyChon
    FROM dbo.SanPham p JOIN @LoaiCu lc ON lc.MaLoai = p.MaLoai
    JOIN @Cu c ON c.Ten = p.TenSanPham AND
        (c.Loai = lc.TenLoai OR EXISTS (SELECT 1 FROM @Loai l WHERE l.TenCu = c.Loai AND l.Ten = lc.TenLoai))
    WHERE LEFT(p.MoTa, LEN(c.MoTaDau) + 1) IN (c.MoTaDau, c.MoTaDau + NCHAR(10))
    UNION
    SELECT p.MaSanPham, c.KhoaHang, NULL
    FROM @Cu c JOIN @Hang h ON h.Khoa = c.KhoaHang JOIN @Loai l ON l.Khoa = h.KhoaLoai
    JOIN dbo.SanPham p ON p.MaLoai = l.Ma AND p.TenSanPham = h.Ten
    WHERE c.TuyChon IS NULL
        AND LEFT(p.MoTa, LEN(c.MoTaDau) + 1) IN (c.MoTaDau, c.MoTaDau + NCHAR(10));

    INSERT @CanRaSoat
    SELECT MaSanPham, N'Mặt hàng mẫu v1 thiếu thông tin để ghép đúng tùy chọn.'
    FROM @V1 WHERE KhoaHang IS NULL;

    DECLARE @UngVienGoc TABLE (KhoaHang INT NOT NULL, MaSanPham INT NOT NULL, PRIMARY KEY (KhoaHang, MaSanPham));
    INSERT @UngVienGoc
    SELECT h.Khoa, p.MaSanPham
    FROM @Hang h JOIN @Loai l ON l.Khoa = h.KhoaLoai
    JOIN dbo.SanPham p ON p.TenSanPham = h.Ten AND p.MaLoai = l.Ma
    WHERE LEFT(p.MoTa, LEN(@TienToV2)) = @TienToV2
    UNION
    SELECT v.KhoaHang, v.MaSanPham FROM @V1 v
    WHERE v.KhoaHang IS NOT NULL AND v.TuyChon IS NULL;

    DECLARE @ChanGoc TABLE (KhoaHang INT PRIMARY KEY);
    INSERT @ChanGoc
    SELECT KhoaHang FROM @UngVienGoc GROUP BY KhoaHang HAVING COUNT(*) > 1
    UNION
    SELECT DISTINCT h.Khoa
    FROM @Hang h JOIN @Loai l ON l.Khoa = h.KhoaLoai
    JOIN dbo.SanPham p ON p.TenSanPham = h.Ten AND p.MaLoai = l.Ma
    WHERE NOT EXISTS (SELECT 1 FROM @UngVienGoc u WHERE u.KhoaHang = h.Khoa AND u.MaSanPham = p.MaSanPham)
    UNION
    SELECT u.KhoaHang FROM @UngVienGoc u
    JOIN dbo.SanPham p ON p.MaSanPham = u.MaSanPham
    WHERE EXISTS (SELECT 1 FROM dbo.BienTheSanPham bt WHERE bt.MaSanPham = p.MaSanPham)
       OR (p.SoLuongTon <> 0 AND EXISTS (SELECT 1 FROM @TuyChon t WHERE t.KhoaHang = u.KhoaHang));

    INSERT @CanRaSoat
    SELECT p.MaSanPham, N'Tên sản phẩm gốc bị trùng hoặc xung đột cấu trúc/tồn kho.'
    FROM @Hang h JOIN @ChanGoc c ON c.KhoaHang = h.Khoa
    JOIN dbo.SanPham p ON p.TenSanPham = h.Ten
        OR EXISTS (SELECT 1 FROM @UngVienGoc u WHERE u.KhoaHang = h.Khoa AND u.MaSanPham = p.MaSanPham);

    DECLARE @Goc TABLE (KhoaHang INT PRIMARY KEY, MaSanPham INT UNIQUE NOT NULL);
    INSERT @Goc
    SELECT KhoaHang, MaSanPham FROM @UngVienGoc u
    WHERE NOT EXISTS (SELECT 1 FROM @ChanGoc c WHERE c.KhoaHang = u.KhoaHang);

    -- Giữ giá, tồn và hình ảnh trên sản phẩm được dùng lại.
    UPDATE p SET TenSanPham = h.Ten, MaLoai = l.Ma,
        DonViTinh = CASE WHEN p.DonViTinh = N'Cái' THEN h.DonVi ELSE p.DonViTinh END,
        ThuongHieu = COALESCE(p.ThuongHieu, h.ThuongHieu)
    FROM @Goc g JOIN @Hang h ON h.Khoa = g.KhoaHang JOIN @Loai l ON l.Khoa = h.KhoaLoai
    JOIN dbo.SanPham p ON p.MaSanPham = g.MaSanPham
    JOIN @V1 v ON v.MaSanPham = p.MaSanPham AND v.TuyChon IS NULL;

    DECLARE @HangMoi TABLE (MaSanPham INT PRIMARY KEY);
    INSERT dbo.SanPham (TenSanPham, DonGia, SoLuongTon, MoTa, MaLoai, ThuongHieu, DonViTinh, NgayTao)
    OUTPUT inserted.MaSanPham INTO @HangMoi
    SELECT h.Ten, h.Gia, h.Ton,
        @TienToV2 + COALESCE(h.MoTa, N'Chọn quy cách khi mua.'), l.Ma, h.ThuongHieu, h.DonVi,
        CASE WHEN @KhoTrong = 1 THEN DATEADD(DAY,
            CASE WHEN h.Khoa IN (2, 6, 9, 12, 13, 14, 17, 22, 23, 29, 33, 38, 44, 64) THEN -60
                ELSE -(h.Khoa % 60) END, @BayGio) ELSE @BayGio END
    FROM @Hang h JOIN @Loai l ON l.Khoa = h.KhoaLoai
    WHERE NOT EXISTS (SELECT 1 FROM @Goc g WHERE g.KhoaHang = h.Khoa)
      AND NOT EXISTS (SELECT 1 FROM @ChanGoc c WHERE c.KhoaHang = h.Khoa);

    INSERT @Goc
    SELECT h.Khoa, p.MaSanPham
    FROM @Hang h JOIN @Loai l ON l.Khoa = h.KhoaLoai
    JOIN dbo.SanPham p ON p.TenSanPham = h.Ten AND p.MaLoai = l.Ma
    JOIN @HangMoi moi ON moi.MaSanPham = p.MaSanPham;

    -- Chỉ dùng lại dòng bán có dấu vân tay của seed cũ. Mã hàng và tồn giữ trên chính dòng đó.
    DECLARE @UngVien TABLE (KhoaHang INT NOT NULL, Ten NVARCHAR(100) NOT NULL, MaSanPham INT NOT NULL,
        PRIMARY KEY (KhoaHang, Ten, MaSanPham));
    INSERT @UngVien
    SELECT t.KhoaHang, t.Ten, p.MaSanPham
    FROM @TuyChon t JOIN @Hang h ON h.Khoa = t.KhoaHang
    JOIN dbo.SanPham p ON p.TenSanPham = h.GocCuDemo + N' ' + t.TenCuDemo
        AND p.MoTa = N'Sản phẩm demo. Quy cách: ' + t.TenCuDemo + N'.'
    UNION
    SELECT KhoaHang, TuyChon, MaSanPham FROM @V1 WHERE TuyChon IS NOT NULL;

    -- Hàng đã liên kết đúng hoặc vị trí đã có biến thể thật không cần tạo lại.
    DELETE u FROM @UngVien u JOIN @Goc g ON g.KhoaHang = u.KhoaHang
    JOIN dbo.BienTheSanPham bt ON bt.MaSanPham = u.MaSanPham AND bt.MaSanPhamGoc = g.MaSanPham AND bt.TenTuyChon = u.Ten;

    DECLARE @LoaiTru TABLE (KhoaHang INT NOT NULL, Ten NVARCHAR(100) NOT NULL, LyDo NVARCHAR(220) NOT NULL,
        PRIMARY KEY (KhoaHang, Ten));
    INSERT @LoaiTru
    SELECT KhoaHang, Ten, N'Nhiều mã hàng cũ khớp cùng một tùy chọn.'
    FROM @UngVien GROUP BY KhoaHang, Ten HAVING COUNT(*) > 1;

    INSERT @LoaiTru
    SELECT u.KhoaHang, u.Ten, N'Biến thể xung đột, có đánh giá riêng hoặc có thể đổi giá bán khi gom.'
    FROM @UngVien u
    LEFT JOIN @Goc g ON g.KhoaHang = u.KhoaHang
    JOIN dbo.SanPham con ON con.MaSanPham = u.MaSanPham
    LEFT JOIN dbo.SanPham cha ON cha.MaSanPham = g.MaSanPham
    WHERE NOT EXISTS (SELECT 1 FROM @LoaiTru x WHERE x.KhoaHang = u.KhoaHang AND x.Ten = u.Ten)
        AND (g.MaSanPham IS NULL OR u.MaSanPham = g.MaSanPham
            OR (con.TrangThai = 1 AND cha.TrangThai = 0)
            OR EXISTS (SELECT 1 FROM dbo.DanhGia dg WHERE dg.MaSanPham = u.MaSanPham)
            OR EXISTS (SELECT 1 FROM dbo.BienTheSanPham bt
                WHERE bt.MaSanPham = u.MaSanPham OR bt.MaSanPhamGoc = u.MaSanPham
                    OR (bt.MaSanPhamGoc = g.MaSanPham AND bt.TenTuyChon = u.Ten))
            OR EXISTS (SELECT 1 FROM dbo.SanPhamKhuyenMai km
                WHERE km.MaSanPham = g.MaSanPham AND NOT EXISTS
                (SELECT 1 FROM dbo.SanPhamKhuyenMai cu WHERE cu.MaSanPham = u.MaSanPham AND cu.MaKhuyenMai = km.MaKhuyenMai)));

    INSERT @CanRaSoat
    SELECT u.MaSanPham, x.LyDo FROM @UngVien u JOIN @LoaiTru x ON x.KhoaHang = u.KhoaHang AND x.Ten = u.Ten;

    INSERT dbo.BienTheSanPham (MaSanPham, MaSanPhamGoc, TenTuyChon)
    SELECT u.MaSanPham, g.MaSanPham, u.Ten
    FROM @UngVien u JOIN @Goc g ON g.KhoaHang = u.KhoaHang
    WHERE NOT EXISTS (SELECT 1 FROM @LoaiTru x WHERE x.KhoaHang = u.KhoaHang AND x.Ten = u.Ten);

    UPDATE con SET MaLoai = cha.MaLoai, ThuongHieu = cha.ThuongHieu, DonViTinh = cha.DonViTinh
    FROM dbo.BienTheSanPham b JOIN @Goc g ON g.MaSanPham = b.MaSanPhamGoc
    JOIN dbo.SanPham cha ON cha.MaSanPham = b.MaSanPhamGoc
    JOIN dbo.SanPham con ON con.MaSanPham = b.MaSanPham
    WHERE EXISTS (SELECT 1 FROM @UngVien u WHERE u.MaSanPham = b.MaSanPham)
       OR EXISTS (SELECT 1 FROM @V1 v WHERE v.MaSanPham = b.MaSanPhamGoc AND v.TuyChon IS NULL);

    -- Lưu đủ quy cách cho nhóm mới và bổ sung phần thiếu của nhóm đã nâng cấp.
    DECLARE @Mau TABLE (KhoaHang INT NOT NULL, Ten NVARCHAR(100) NOT NULL,
        TenDong NVARCHAR(200) UNIQUE NOT NULL, PRIMARY KEY (KhoaHang, Ten));
    INSERT @Mau
    SELECT t.KhoaHang, t.Ten, h.Ten + N' – ' + t.Ten
    FROM @TuyChon t JOIN @Hang h ON h.Khoa = t.KhoaHang JOIN @Goc g ON g.KhoaHang = t.KhoaHang
    WHERE NOT EXISTS (SELECT 1 FROM @LoaiTru x WHERE x.KhoaHang = t.KhoaHang AND x.Ten = t.Ten)
        AND NOT EXISTS (SELECT 1 FROM dbo.BienTheSanPham b WHERE b.MaSanPhamGoc = g.MaSanPham AND b.TenTuyChon = t.Ten);

    INSERT @CanRaSoat
    SELECT p.MaSanPham, N'Tên dòng bán đã tồn tại nhưng chưa được liên kết đúng.'
    FROM @Mau m JOIN dbo.SanPham p ON p.TenSanPham = m.TenDong;

    INSERT dbo.SanPham (TenSanPham, DonGia, SoLuongTon, MoTa, MaLoai, ThuongHieu, DonViTinh, NgayTao)
    OUTPUT inserted.MaSanPham INTO @HangMoi
    SELECT m.TenDong, t.Gia, t.Ton, cha.MoTa, cha.MaLoai, cha.ThuongHieu, cha.DonViTinh, cha.NgayTao
    FROM @Mau m JOIN @TuyChon t ON t.KhoaHang = m.KhoaHang AND t.Ten = m.Ten
    JOIN @Goc g ON g.KhoaHang = m.KhoaHang JOIN dbo.SanPham cha ON cha.MaSanPham = g.MaSanPham
    WHERE NOT EXISTS (SELECT 1 FROM dbo.SanPham p WHERE p.TenSanPham = m.TenDong);

    INSERT dbo.BienTheSanPham (MaSanPham, MaSanPhamGoc, TenTuyChon)
    SELECT p.MaSanPham, g.MaSanPham, m.Ten
    FROM @Mau m JOIN @Goc g ON g.KhoaHang = m.KhoaHang
    JOIN dbo.SanPham p ON p.TenSanPham = m.TenDong JOIN @HangMoi moi ON moi.MaSanPham = p.MaSanPham;

    -- Các dòng demo đã bị sửa tên hoặc quy cách không đủ chắc chắn để ghép.
    INSERT @CanRaSoat
    SELECT p.MaSanPham, N'Dòng demo cũ chưa có ánh xạ tin cậy.'
    FROM dbo.SanPham p
    WHERE p.MoTa LIKE N'Sản phẩm demo. %'
        AND NOT EXISTS (SELECT 1 FROM dbo.BienTheSanPham bt WHERE bt.MaSanPham = p.MaSanPham)
        AND NOT EXISTS (SELECT 1 FROM @CanRaSoat x WHERE x.MaSanPham = p.MaSanPham);

    INSERT dbo.TaiKhoan
        (TenDangNhap, MatKhauMaHoa, HoTen, Email, SoDienThoai, DiaChi, VaiTro, LaNhanVien, TrangThai)
    SELECT v.Ten, v.MatKhauMaHoa, v.HoTen, v.Ten + N'@vanphongpham.test',
        CASE v.Ten WHEN N'khach01' THEN '0000000001' WHEN N'khach02' THEN '0000000002' END,
        CASE WHEN v.LaNhanVien = 0 THEN N'Địa chỉ giao hàng giả lập' END, 0, v.LaNhanVien, 1
    FROM @TaiKhoanMau v
    WHERE (@KhoTrong = 1 OR v.LaNhanVien = 0)
        AND NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan t WHERE t.TenDangNhap = v.Ten OR t.Email = v.Ten + N'@vanphongpham.test');

    DECLARE @Admin INT = (SELECT MaTaiKhoan FROM dbo.TaiKhoan WHERE TenDangNhap = N'admin');
    IF @Admin IS NOT NULL
        INSERT dbo.LichSuKho (MaSanPham, MaTaiKhoan, Loai, SoLuongThayDoi, TonSau, GhiChu, ThoiDiem)
        SELECT p.MaSanPham, @Admin, N'Nhap', p.SoLuongTon, p.SoLuongTon, N'Tồn ban đầu SQL v2',
            CASE WHEN @KhoTrong = 1 THEN p.NgayTao ELSE @BayGio END
        FROM @HangMoi moi JOIN dbo.SanPham p ON p.MaSanPham = moi.MaSanPham
        WHERE p.SoLuongTon > 0;

    IF @KhoTrong = 1 AND @CoDon = 0
    BEGIN
        IF (SELECT COUNT(*) FROM @Goc) <> 70
            THROW 51003, N'Database mới chưa nhận đủ 70 sản phẩm.', 1;

        INSERT dbo.KhuyenMai (TenKhuyenMai, MoTa, PhanTramGiam, NgayBatDau, NgayKetThuc, TrangThai)
        SELECT m.Ten, m.MoTa, m.Giam, DATEADD(DAY, -60, @BayGio), DATEADD(DAY, 30, @BayGio), 1
        FROM (VALUES
            (N'Góc học tập', N'Khuyến mãi mẫu cho bút và sổ.', 15),
            (N'Giấy và hồ sơ', N'Khuyến mãi mẫu cho giấy và bìa.', 10)
        ) m(Ten, MoTa, Giam)
        WHERE NOT EXISTS (SELECT 1 FROM dbo.KhuyenMai km WHERE km.TenKhuyenMai = m.Ten);

        INSERT dbo.SanPhamKhuyenMai (MaSanPham, MaKhuyenMai)
        SELECT g.MaSanPham, km.MaKhuyenMai
        FROM (VALUES (38, N'Góc học tập'), (33, N'Góc học tập'),
            (9, N'Giấy và hồ sơ'), (22, N'Giấy và hồ sơ')) m(KhoaHang, Ten)
        JOIN @Goc g ON g.KhoaHang = m.KhoaHang
        JOIN dbo.KhuyenMai km ON km.TenKhuyenMai = m.Ten
        WHERE NOT EXISTS (SELECT 1 FROM dbo.SanPhamKhuyenMai x
            WHERE x.MaSanPham = g.MaSanPham AND x.MaKhuyenMai = km.MaKhuyenMai);

        INSERT dbo.MaGiamGia (Ma, PhanTram, SoTien, DonToiThieu, HetHan, LuotToiDa)
        SELECT m.Ma, m.PhanTram, m.SoTien, m.ToiThieu, DATEADD(DAY, 30, @BayGio), m.ToiDa
        FROM (VALUES (N'VPP10', 10, NULL, 50000, 50), (N'GIAM20K', NULL, 20000, 150000, 30))
            m(Ma, PhanTram, SoTien, ToiThieu, ToiDa)
        WHERE NOT EXISTS (SELECT 1 FROM dbo.MaGiamGia v WHERE v.Ma = m.Ma);

        DECLARE @Khach01 INT = (SELECT MaTaiKhoan FROM dbo.TaiKhoan WHERE TenDangNhap = N'khach01' AND VaiTro = 0 AND LaNhanVien = 0);
        DECLARE @Khach02 INT = (SELECT MaTaiKhoan FROM dbo.TaiKhoan WHERE TenDangNhap = N'khach02' AND VaiTro = 0 AND LaNhanVien = 0);
        IF @Admin IS NULL OR @Khach01 IS NULL OR @Khach02 IS NULL
            THROW 51004, N'Thiếu tài khoản mẫu đúng vai trò để tạo đơn.', 1;

        DECLARE @Sku TABLE (So INT PRIMARY KEY, MaSanPham INT UNIQUE NOT NULL, MaGoc INT NOT NULL);
        INSERT @Sku
        SELECT ROW_NUMBER() OVER (ORDER BY g.KhoaHang), COALESCE(chon.MaSanPham, g.MaSanPham), g.MaSanPham
        FROM @Goc g JOIN dbo.SanPham p ON p.MaSanPham = g.MaSanPham
        OUTER APPLY (SELECT TOP (1) b.MaSanPham FROM dbo.BienTheSanPham b
            JOIN dbo.SanPham sp ON sp.MaSanPham = b.MaSanPham
            WHERE b.MaSanPhamGoc = g.MaSanPham AND sp.SoLuongTon >= 20 AND sp.TrangThai = 1 ORDER BY b.TenTuyChon) chon
        WHERE g.KhoaHang IN (2, 6, 9, 12, 13, 14, 17, 22, 23, 29, 33, 38, 44, 64)
            AND (chon.MaSanPham IS NOT NULL OR p.SoLuongTon >= 20);

        DECLARE @TongSku INT = (SELECT COUNT(*) FROM @Sku);
        DECLARE @Planner INT = (SELECT MaSanPham FROM @Goc WHERE KhoaHang = 38);
        IF @TongSku <> 14 OR @Planner IS NULL
            THROW 51005, N'Thiếu mặt hàng đủ tồn để tạo đơn mẫu.', 1;

        DECLARE @Don TABLE
        (
            So INT PRIMARY KEY, Ma INT NULL, Khach INT NOT NULL, NhanVien INT NOT NULL,
            Ngay DATETIME2 NOT NULL, TinhTrang NVARCHAR(20) NOT NULL
        );
        INSERT @Don (So, Khach, NhanVien, Ngay, TinhTrang)
        SELECT n.So, CASE WHEN n.So % 2 = 0 AND n.So <> 20 THEN @Khach02 ELSE @Khach01 END,
            COALESCE(t.MaTaiKhoan, @Admin),
            DATEADD(MINUTE, -30, DATEADD(DAY, -(n.So - 1), @BayGio)),
            CASE WHEN n.So <= 7 THEN N'ChoXacNhan' WHEN n.So <= 13 THEN N'DaXacNhan'
                WHEN n.So <= 18 THEN N'DangGiao' WHEN n.So <= 33 THEN N'HoanThanh' ELSE N'DaHuy' END
        FROM (SELECT a.So + 6 * b.So AS So
            FROM (VALUES (1),(2),(3),(4),(5),(6)) a(So)
            CROSS JOIN (VALUES (0),(1),(2),(3),(4),(5)) b(So)) n
        LEFT JOIN dbo.TaiKhoan t ON t.TenDangNhap = N'nv_' + RIGHT(N'0' + CONVERT(NVARCHAR(2), 1 + (n.So - 1) % 10), 2)
            AND t.LaNhanVien = 1 AND t.VaiTro = 0;

        DECLARE @ChiTiet TABLE (SoDon INT NOT NULL, MaSanPham INT NOT NULL, SoLuong INT NOT NULL,
            Ten NVARCHAR(200) NOT NULL, TuyChon NVARCHAR(100) NULL, Gia DECIMAL(18,2) NOT NULL,
            PRIMARY KEY (SoDon, MaSanPham));
        INSERT @ChiTiet
        SELECT d.So, h.MaSanPham, h.SoLuong, COALESCE(cha.TenSanPham, p.TenSanPham),
            bt.TenTuyChon, ROUND(p.DonGia * (1 - COALESCE(km.Giam, 0) / 100.0), 2)
        FROM @Don d
        JOIN @Sku sku ON sku.So = 1 + (d.So - 1) % @TongSku
        JOIN @Sku boSung ON boSung.So = 1 + (d.So + 3) % @TongSku
        CROSS APPLY
        (
            SELECT CASE WHEN d.TinhTrang = N'HoanThanh' AND d.So % 2 = 0 THEN @Planner ELSE sku.MaSanPham END,
                CASE WHEN d.TinhTrang = N'HoanThanh' AND d.So % 2 = 0 THEN 2 ELSE 1 END
            UNION ALL
            SELECT boSung.MaSanPham, 1
            WHERE boSung.MaSanPham <> CASE WHEN d.TinhTrang = N'HoanThanh' AND d.So % 2 = 0 THEN @Planner ELSE sku.MaSanPham END
        ) h(MaSanPham, SoLuong)
        JOIN dbo.SanPham p ON p.MaSanPham = h.MaSanPham
        LEFT JOIN dbo.BienTheSanPham bt ON bt.MaSanPham = p.MaSanPham
        LEFT JOIN dbo.SanPham cha ON cha.MaSanPham = bt.MaSanPhamGoc
        OUTER APPLY (SELECT MAX(k.PhanTramGiam) Giam FROM dbo.SanPhamKhuyenMai sk
            JOIN dbo.KhuyenMai k ON k.MaKhuyenMai = sk.MaKhuyenMai
            WHERE (sk.MaSanPham = p.MaSanPham OR sk.MaSanPham = bt.MaSanPhamGoc)
                AND k.TrangThai = 1 AND d.Ngay BETWEEN k.NgayBatDau AND k.NgayKetThuc) km;

        DECLARE @MaDonMoi TABLE (Ma INT PRIMARY KEY, GhiChu NVARCHAR(500));
        INSERT dbo.DonHang
            (MaTaiKhoan, NgayDat, NgayGiaoDuKien, NgayHoanThanh, DaTruTon, TenNguoiNhan, SoDienThoaiNhan, DiaChiNhan,
             GhiChu, TrangThai, TongTien, PhiVanChuyen)
        OUTPUT inserted.MaDonHang, inserted.GhiChu INTO @MaDonMoi
        SELECT d.Khach, d.Ngay, CONVERT(DATE, DATEADD(DAY, 2, d.Ngay)),
            CASE WHEN d.TinhTrang = N'HoanThanh' THEN DATEADD(MINUTE, 22, d.Ngay) END,
            CASE WHEN d.TinhTrang = N'DaHuy' THEN 0 ELSE 1 END,
            tk.HoTen, tk.SoDienThoai, tk.DiaChi, CONCAT(N'Đơn mẫu SQL v2 #', d.So), d.TinhTrang,
            t.TienHang + phi.Tien, phi.Tien
        FROM @Don d JOIN dbo.TaiKhoan tk ON tk.MaTaiKhoan = d.Khach
        CROSS APPLY (SELECT SUM(c.Gia * c.SoLuong) AS TienHang FROM @ChiTiet c WHERE c.SoDon = d.So) t
        CROSS APPLY (VALUES (CASE WHEN t.TienHang >= 300000 THEN 0 ELSE 25000 END)) phi(Tien);

        UPDATE d SET Ma = m.Ma FROM @Don d JOIN @MaDonMoi m ON m.GhiChu = CONCAT(N'Đơn mẫu SQL v2 #', d.So);

        INSERT dbo.ChiTietDonHang (MaDonHang, MaSanPham, TenSanPhamLucDat, TenTuyChonLucDat, SoLuong, DonGia)
        SELECT d.Ma, c.MaSanPham, c.Ten, c.TuyChon, c.SoLuong, c.Gia
        FROM @ChiTiet c JOIN @Don d ON d.So = c.SoDon;

        INSERT dbo.LichSuTrangThaiDonHang (MaDonHang, MaTaiKhoan, TrangThai, ThoiDiem, LyDo)
        SELECT d.Ma, h.MaTaiKhoan, h.TrangThai, DATEADD(MINUTE, h.Phut, d.Ngay), h.LyDo
        FROM @Don d CROSS APPLY
        (
            SELECT d.Khach, N'ChoXacNhan', 0, CONVERT(NVARCHAR(500), NULL)
            UNION ALL SELECT d.NhanVien, N'DaXacNhan', 6, NULL
                WHERE d.TinhTrang IN (N'DaXacNhan', N'DangGiao', N'HoanThanh')
            UNION ALL SELECT d.NhanVien, N'DangGiao', 13, NULL WHERE d.TinhTrang IN (N'DangGiao', N'HoanThanh')
            UNION ALL SELECT d.NhanVien, N'HoanThanh', 22, NULL WHERE d.TinhTrang = N'HoanThanh'
            UNION ALL SELECT d.NhanVien, N'DaHuy', 9, N'Hủy đơn minh họa' WHERE d.TinhTrang = N'DaHuy'
        ) h(MaTaiKhoan, TrangThai, Phut, LyDo);

        DECLARE @Kho TABLE (MaSanPham INT, MaDon INT, MaTaiKhoan INT, Luc DATETIME2,
            Loai NVARCHAR(16), ThayDoi INT, TonSau INT, PRIMARY KEY (MaSanPham, Luc, MaDon, Loai));
        INSERT @Kho
        SELECT c.MaSanPham, d.Ma, h.MaTaiKhoan, DATEADD(MINUTE, h.Phut, d.Ngay), h.Loai, h.ThayDoi,
            p.SoLuongTon + SUM(h.ThayDoi) OVER (PARTITION BY c.MaSanPham ORDER BY d.Ngay, h.Phut, d.Ma ROWS UNBOUNDED PRECEDING)
        FROM @ChiTiet c JOIN @Don d ON d.So = c.SoDon JOIN dbo.SanPham p ON p.MaSanPham = c.MaSanPham
        CROSS APPLY
        (
            SELECT d.Khach, 0, N'Xuat', -c.SoLuong
            UNION ALL SELECT d.NhanVien, 9, N'Hoan', c.SoLuong WHERE d.TinhTrang = N'DaHuy'
        ) h(MaTaiKhoan, Phut, Loai, ThayDoi);

        IF EXISTS (SELECT 1 FROM @Kho WHERE TonSau < 0)
            THROW 51006, N'Tồn kho trong đơn mẫu không đủ.', 1;

        INSERT dbo.LichSuKho (MaSanPham, MaTaiKhoan, MaDonHang, Loai, SoLuongThayDoi, TonSau, GhiChu, ThoiDiem)
        SELECT MaSanPham, MaTaiKhoan, MaDon, Loai, ThayDoi, TonSau, N'Đơn mẫu SQL v2', Luc FROM @Kho;

        UPDATE p SET SoLuongTon = p.SoLuongTon + k.Chenh
        FROM dbo.SanPham p JOIN (SELECT MaSanPham, SUM(ThayDoi) Chenh FROM @Kho GROUP BY MaSanPham) k ON k.MaSanPham = p.MaSanPham;

        INSERT dbo.DanhGia (MaSanPham, MaTaiKhoan, SoSao, BinhLuan, NgayTao)
        SELECT @Planner, @Khach01, 5, N'Bố cục theo tuần dễ theo dõi.', DATEADD(DAY, -2, @BayGio)
        WHERE EXISTS
        (
            SELECT 1 FROM @ChiTiet ct JOIN @Don d ON d.So = ct.SoDon
            WHERE d.Khach = @Khach01 AND d.TinhTrang = N'HoanThanh' AND ct.MaSanPham = @Planner
        );
    END;

    COMMIT TRANSACTION;

    SELECT (SELECT COUNT(*) FROM @Loai WHERE Cha IS NULL) AS NhomGocV2,
        (SELECT COUNT(*) FROM @Loai WHERE Cha IS NOT NULL) AS NhomConV2,
        (SELECT COUNT(*) FROM @Goc) AS SanPhamV2,
        (SELECT COUNT(*) FROM dbo.BienTheSanPham b JOIN @Goc g ON g.MaSanPham = b.MaSanPhamGoc) AS TuyChonV2,
        (SELECT COUNT(*) FROM dbo.TaiKhoan WHERE LaNhanVien = 1 AND VaiTro = 0 AND TrangThai = 1) AS NhanVienHoatDong,
        (SELECT COUNT(*) FROM dbo.DonHang) AS DonHang;
    SELECT DISTINCT r.MaSanPham, sp.TenSanPham, r.LyDo
    FROM @CanRaSoat r JOIN dbo.SanPham sp ON sp.MaSanPham = r.MaSanPham
    ORDER BY r.MaSanPham, r.LyDo;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
