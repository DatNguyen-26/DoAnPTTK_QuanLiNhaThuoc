/* ============================================================
   QUAN LY NHA THUOC - DATABASE - SQL SERVER
   Chay bang SQL Server Management Studio (SSMS).
   MatKhauHash trong du lieu mau chi la chuoi placeholder.
   Ung dung that phai hash mat khau bang BCrypt/Argon2.
   ============================================================ */
IF DB_ID(N'QuanLyNhaThuoc') IS NULL CREATE DATABASE QuanLyNhaThuoc;
GO
USE QuanLyNhaThuoc;
GO

/* Khoi tao lai schema: cac lenh DROP nay xoa du lieu cu trong DB. */
DROP PROCEDURE IF EXISTS dbo.sp_XacNhanThanhToan;
DROP PROCEDURE IF EXISTS dbo.sp_LapHoaDon;
DROP PROCEDURE IF EXISTS dbo.sp_TiepNhanKhachHang;
DROP PROCEDURE IF EXISTS dbo.sp_DieuChinhTonKho;
DROP PROCEDURE IF EXISTS dbo.sp_DuyetPhieuKiemKe;
DROP PROCEDURE IF EXISTS dbo.sp_GuiPhieuKiemKe;
DROP PROCEDURE IF EXISTS dbo.sp_XacNhanPhieuNhap;
GO
DROP TYPE IF EXISTS dbo.TVP_ChiTietTiepNhan;
GO
DROP TABLE IF EXISTS dbo.LichSuYeuCauDonThuoc;
DROP TABLE IF EXISTS dbo.YeuCauDonThuocTrucTuyen;
DROP TABLE IF EXISTS dbo.LichSuDonHangOnline;
DROP TABLE IF EXISTS dbo.ChiTietDonHangOnline;
DROP TABLE IF EXISTS dbo.DonHangOnline;
DROP TABLE IF EXISTS dbo.TaiKhoanKhachHang;
DROP TABLE IF EXISTS dbo.LichSuDieuChinhTonKho;
DROP TABLE IF EXISTS dbo.ChiTietKiemKe;
DROP TABLE IF EXISTS dbo.PhieuKiemKe;
DROP TABLE IF EXISTS dbo.ThanhToan;
DROP TABLE IF EXISTS dbo.ChiTietHoaDon;
DROP TABLE IF EXISTS dbo.HoaDon;
DROP TABLE IF EXISTS dbo.ChiTietDonThuoc;
DROP TABLE IF EXISTS dbo.DonThuoc;
DROP TABLE IF EXISTS dbo.ChiTietPhieuTiepNhan;
DROP TABLE IF EXISTS dbo.PhieuTiepNhan;
DROP TABLE IF EXISTS dbo.ChiTietPhieuNhap;
DROP TABLE IF EXISTS dbo.PhieuNhap;
DROP TABLE IF EXISTS dbo.LoThuoc;
DROP TABLE IF EXISTS dbo.TaiKhoan;
DROP TABLE IF EXISTS dbo.KhachHang;
DROP TABLE IF EXISTS dbo.NhanVien;
DROP TABLE IF EXISTS dbo.Thuoc;
DROP TABLE IF EXISTS dbo.NhaCungCap;
GO

/* 1-6. Danh muc va tai khoan */
CREATE TABLE dbo.NhaCungCap(
 MaNCC VARCHAR(20) PRIMARY KEY, TenNCC NVARCHAR(200) NOT NULL,
 DiaChi NVARCHAR(300), SoDienThoai VARCHAR(20), Email VARCHAR(150),
 CONSTRAINT UQ_NCC_SDT UNIQUE(SoDienThoai));

CREATE TABLE dbo.Thuoc(
 MaThuoc VARCHAR(20) PRIMARY KEY, TenThuoc NVARCHAR(200) NOT NULL,
 HamLuong NVARCHAR(100), DangBaoChe NVARCHAR(100), DonViTinh NVARCHAR(50) NOT NULL,
 DonGiaBan DECIMAL(18,2) NOT NULL, NhaSanXuat NVARCHAR(200),
 TacDung NVARCHAR(500), TacDungPhu NVARCHAR(500),
 LaThuocKeDon BIT NOT NULL CONSTRAINT DF_Thuoc_KeDon DEFAULT 0,
 TrangThai NVARCHAR(30) NOT NULL CONSTRAINT DF_Thuoc_TT DEFAULT N'DangKinhDoanh',
 CONSTRAINT CK_Thuoc_Gia CHECK(DonGiaBan>=0),
 CONSTRAINT CK_Thuoc_TT CHECK(TrangThai IN(N'DangKinhDoanh',N'NgungKinhDoanh')));

CREATE TABLE dbo.NhanVien(
 MaNV VARCHAR(20) PRIMARY KEY, HoTen NVARCHAR(150) NOT NULL,
 SoDienThoai VARCHAR(20), VaiTro NVARCHAR(50) NOT NULL,
 TrangThai NVARCHAR(20) NOT NULL CONSTRAINT DF_NV_TT DEFAULT N'DangLam',
 CONSTRAINT CK_NV_VaiTro CHECK(VaiTro IN(N'QuanLy',N'NhanVienKho',N'NhanVienBanHang',N'DuocSi')),
 CONSTRAINT CK_NV_TT CHECK(TrangThai IN(N'DangLam',N'NgungLam')));

CREATE TABLE dbo.TaiKhoan(
 MaTaiKhoan VARCHAR(20) PRIMARY KEY, TenDangNhap VARCHAR(100) NOT NULL UNIQUE,
 MatKhauHash NVARCHAR(255) NOT NULL, MaNV VARCHAR(20) NULL, MaKH VARCHAR(20) NULL, Email NVARCHAR(254) NULL,
 TrangThai NVARCHAR(20) NOT NULL DEFAULT N'HoatDong',
 NgayTao DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
 CONSTRAINT FK_TK_NV FOREIGN KEY(MaNV) REFERENCES dbo.NhanVien(MaNV),
 CONSTRAINT CK_TK_ChuSoHuu CHECK((MaNV IS NOT NULL AND MaKH IS NULL) OR (MaNV IS NULL AND MaKH IS NOT NULL)),
 CONSTRAINT CK_TK_TT CHECK(TrangThai IN(N'HoatDong',N'Khoa')));

CREATE TABLE dbo.KhachHang(
 MaKH VARCHAR(20) PRIMARY KEY, TenKH NVARCHAR(150) NOT NULL,
 SoDienThoai VARCHAR(20), DiaChi NVARCHAR(300));
ALTER TABLE dbo.TaiKhoan ADD CONSTRAINT FK_TK_KH FOREIGN KEY(MaKH) REFERENCES dbo.KhachHang(MaKH);
CREATE UNIQUE INDEX UX_TK_MaNV ON dbo.TaiKhoan(MaNV) WHERE MaNV IS NOT NULL;
CREATE UNIQUE INDEX UX_TK_MaKH ON dbo.TaiKhoan(MaKH) WHERE MaKH IS NOT NULL;
CREATE UNIQUE INDEX UX_TK_Email ON dbo.TaiKhoan(Email) WHERE Email IS NOT NULL;

CREATE TABLE dbo.LoThuoc(
 MaLo VARCHAR(20) PRIMARY KEY, SoLo VARCHAR(50) NOT NULL,
 HanSuDung DATE NOT NULL, SoLuongTon INT NOT NULL DEFAULT 0,
 TrangThai NVARCHAR(30) NOT NULL DEFAULT N'DangBan',
 MaThuoc VARCHAR(20) NOT NULL, ViTriLuuTru NVARCHAR(100),
 CONSTRAINT FK_Lo_Thuoc FOREIGN KEY(MaThuoc) REFERENCES dbo.Thuoc(MaThuoc),
 CONSTRAINT UQ_Lo_MaLo_MaThuoc UNIQUE(MaLo,MaThuoc),
 CONSTRAINT CK_Lo_SL CHECK(SoLuongTon>=0),
 CONSTRAINT CK_Lo_TT CHECK(TrangThai IN(N'DangBan',N'TamNgung',N'HetHan',N'HuHong',N'ChoXuLy')));

/* 7-8. Nhap thuoc */
CREATE TABLE dbo.PhieuNhap(
 MaPhieuNhap VARCHAR(20) PRIMARY KEY, NgayNhap DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
 TongTien DECIMAL(18,2) NOT NULL DEFAULT 0, TrangThai NVARCHAR(30) NOT NULL DEFAULT N'ChoXacNhan',
 MaNCC VARCHAR(20) NOT NULL, MaNV VARCHAR(20) NOT NULL,
 SoChungTu NVARCHAR(100), GhiChu NVARCHAR(500),
 CONSTRAINT FK_PN_NCC FOREIGN KEY(MaNCC) REFERENCES dbo.NhaCungCap(MaNCC),
 CONSTRAINT FK_PN_NV FOREIGN KEY(MaNV) REFERENCES dbo.NhanVien(MaNV),
 CONSTRAINT CK_PN_Tien CHECK(TongTien>=0),
 CONSTRAINT CK_PN_TT CHECK(TrangThai IN(N'ChoXacNhan',N'DaXacNhan',N'Huy')));

CREATE TABLE dbo.ChiTietPhieuNhap(
 MaCTPN VARCHAR(20) PRIMARY KEY, SoLuongNhap INT NOT NULL,
 DonGiaNhap DECIMAL(18,2) NOT NULL, ThanhTien DECIMAL(18,2) NOT NULL,
 MaPhieuNhap VARCHAR(20) NOT NULL, MaThuoc VARCHAR(20) NOT NULL, MaLo VARCHAR(20) NOT NULL,
 CONSTRAINT FK_CTPN_PN FOREIGN KEY(MaPhieuNhap) REFERENCES dbo.PhieuNhap(MaPhieuNhap),
 CONSTRAINT FK_CTPN_Thuoc FOREIGN KEY(MaThuoc) REFERENCES dbo.Thuoc(MaThuoc),
 CONSTRAINT FK_CTPN_Lo FOREIGN KEY(MaLo,MaThuoc) REFERENCES dbo.LoThuoc(MaLo,MaThuoc),
 CONSTRAINT CK_CTPN_SL CHECK(SoLuongNhap>0),
 CONSTRAINT CK_CTPN_Gia CHECK(DonGiaNhap>=0 AND ThanhTien>=0));

/* 9-12. Tiep nhan va don thuoc */
CREATE TABLE dbo.PhieuTiepNhan(
 MaPhieuTiepNhan VARCHAR(20) PRIMARY KEY, NgayTiepNhan DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
 NoiDungYeuCau NVARCHAR(1000), TrangThai NVARCHAR(30) NOT NULL DEFAULT N'DangTiepNhan',
 MaKH VARCHAR(20), MaNV VARCHAR(20) NULL, GhiChu NVARCHAR(1000),
 TenNguoiNhan NVARCHAR(150), SoDienThoaiNhan VARCHAR(20), DiaChiNhan NVARCHAR(500),
 PhuongThucThanhToan NVARCHAR(30), LaDonTrucTuyen BIT NOT NULL DEFAULT 0,
 CONSTRAINT FK_TN_KH FOREIGN KEY(MaKH) REFERENCES dbo.KhachHang(MaKH),
 CONSTRAINT FK_TN_NV FOREIGN KEY(MaNV) REFERENCES dbo.NhanVien(MaNV),
 CONSTRAINT CK_TN_TT CHECK(TrangThai IN(N'DangTiepNhan',N'ChoXacNhan',N'DaXacNhan',N'DaLapHoaDon',N'DangXuLy',N'DaHoanThanh',N'DaHuy')));

CREATE TABLE dbo.ChiTietPhieuTiepNhan(
 MaCTTiepNhan VARCHAR(20) PRIMARY KEY, MaPhieuTiepNhan VARCHAR(20) NOT NULL,
 MaThuoc VARCHAR(20) NOT NULL, SoLuongYeuCau INT NOT NULL, GhiChu NVARCHAR(300), DonGiaLucDat DECIMAL(18,2) NULL,
 CONSTRAINT FK_CTTN_TN FOREIGN KEY(MaPhieuTiepNhan) REFERENCES dbo.PhieuTiepNhan(MaPhieuTiepNhan),
 CONSTRAINT FK_CTTN_Thuoc FOREIGN KEY(MaThuoc) REFERENCES dbo.Thuoc(MaThuoc),
 CONSTRAINT UQ_CTTN_TN_Thuoc UNIQUE(MaPhieuTiepNhan,MaThuoc),
 CONSTRAINT CK_CTTN_SL CHECK(SoLuongYeuCau>0));

CREATE TABLE dbo.DonThuoc(
 MaDonThuoc VARCHAR(20) PRIMARY KEY, SoDonThuoc NVARCHAR(100), NgayKeDon DATE,
 BacSiKeDon NVARCHAR(150), CoSoKham NVARCHAR(200),
 MaPhieuTiepNhan VARCHAR(20) NOT NULL UNIQUE, GhiChu NVARCHAR(1000),
 TepDonThuoc VARBINARY(MAX), TenTep NVARCHAR(255), LoaiTep VARCHAR(50),
 TrangThai NVARCHAR(30) NOT NULL DEFAULT N'DaXacMinh', LyDoXuLy NVARCHAR(500),
 MaNVXuLy VARCHAR(20), NgayGui DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(), NgayXuLy DATETIME2(0),
 CONSTRAINT FK_DT_TN FOREIGN KEY(MaPhieuTiepNhan) REFERENCES dbo.PhieuTiepNhan(MaPhieuTiepNhan),
 CONSTRAINT FK_DT_NV FOREIGN KEY(MaNVXuLy) REFERENCES dbo.NhanVien(MaNV),
 CONSTRAINT CK_DT_TT CHECK(TrangThai IN(N'ChoXacMinh',N'CanBoSung',N'DaXacMinh',N'TuChoi')));

CREATE TABLE dbo.ChiTietDonThuoc(
 MaCTDonThuoc VARCHAR(20) PRIMARY KEY, MaDonThuoc VARCHAR(20) NOT NULL,
 MaThuoc VARCHAR(20) NOT NULL, HamLuongKeDon NVARCHAR(100), SoLuong INT NOT NULL,
 LieuDung NVARCHAR(200), TanSuat NVARCHAR(100), ThoiGianDung NVARCHAR(100),
 HuongDanSuDung NVARCHAR(500),
 CONSTRAINT FK_CTDT_DT FOREIGN KEY(MaDonThuoc) REFERENCES dbo.DonThuoc(MaDonThuoc),
 CONSTRAINT FK_CTDT_Thuoc FOREIGN KEY(MaThuoc) REFERENCES dbo.Thuoc(MaThuoc),
 CONSTRAINT CK_CTDT_SL CHECK(SoLuong>0));

/* 13-15. Hoa don va thanh toan */
CREATE TABLE dbo.HoaDon(
 MaHoaDon VARCHAR(20) PRIMARY KEY, NgayLap DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
 TongTien DECIMAL(18,2) NOT NULL DEFAULT 0, TrangThai NVARCHAR(30) NOT NULL DEFAULT N'ChoThanhToan',
 MaKH VARCHAR(20), MaNV VARCHAR(20) NOT NULL, MaPhieuTiepNhan VARCHAR(20),
 CONSTRAINT FK_HD_KH FOREIGN KEY(MaKH) REFERENCES dbo.KhachHang(MaKH),
 CONSTRAINT FK_HD_NV FOREIGN KEY(MaNV) REFERENCES dbo.NhanVien(MaNV),
 CONSTRAINT FK_HD_TN FOREIGN KEY(MaPhieuTiepNhan) REFERENCES dbo.PhieuTiepNhan(MaPhieuTiepNhan),
 CONSTRAINT CK_HD_Tien CHECK(TongTien>=0),
 CONSTRAINT CK_HD_TT CHECK(TrangThai IN(N'ChoThanhToan',N'DaThanhToan',N'Huy')));
CREATE UNIQUE INDEX UX_HD_TN ON dbo.HoaDon(MaPhieuTiepNhan) WHERE MaPhieuTiepNhan IS NOT NULL;

CREATE TABLE dbo.ChiTietHoaDon(
 MaCTHD VARCHAR(20) PRIMARY KEY, SoLuong INT NOT NULL, DonGiaBan DECIMAL(18,2) NOT NULL,
 ThanhTien DECIMAL(18,2) NOT NULL, MaHoaDon VARCHAR(20) NOT NULL,
 MaThuoc VARCHAR(20) NOT NULL, MaLo VARCHAR(20) NOT NULL,
 CONSTRAINT FK_CTHD_HD FOREIGN KEY(MaHoaDon) REFERENCES dbo.HoaDon(MaHoaDon),
 CONSTRAINT FK_CTHD_Thuoc FOREIGN KEY(MaThuoc) REFERENCES dbo.Thuoc(MaThuoc),
 CONSTRAINT FK_CTHD_Lo FOREIGN KEY(MaLo,MaThuoc) REFERENCES dbo.LoThuoc(MaLo,MaThuoc),
 CONSTRAINT CK_CTHD_SL CHECK(SoLuong>0),
 CONSTRAINT CK_CTHD_Gia CHECK(DonGiaBan>=0 AND ThanhTien>=0));

CREATE TABLE dbo.ThanhToan(
 MaThanhToan VARCHAR(20) PRIMARY KEY, ThoiGian DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
 PhuongThuc NVARCHAR(30) NOT NULL, SoTien DECIMAL(18,2) NOT NULL,
 TrangThai NVARCHAR(30) NOT NULL, MaHoaDon VARCHAR(20) NOT NULL,
 CONSTRAINT FK_TT_HD FOREIGN KEY(MaHoaDon) REFERENCES dbo.HoaDon(MaHoaDon),
 CONSTRAINT CK_TT_PT CHECK(PhuongThuc IN(N'TienMat',N'ChuyenKhoan')),
 CONSTRAINT CK_TT_Tien CHECK(SoTien>=0),
 CONSTRAINT CK_TT_TT CHECK(TrangThai IN(N'ThanhCong',N'ThatBai')));
CREATE UNIQUE INDEX UX_ThanhToan_MaHoaDon_ThanhCong ON dbo.ThanhToan(MaHoaDon) WHERE TrangThai=N'ThanhCong';

/* 16-18. Kiem ke va lich su ton kho */
CREATE TABLE dbo.PhieuKiemKe(
 MaPhieuKiemKe VARCHAR(20) PRIMARY KEY, NgayKiemKe DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
 TrangThai NVARCHAR(30) NOT NULL DEFAULT N'Nhap', GhiChu NVARCHAR(500),
 MaNV VARCHAR(20) NOT NULL, MaNVDuyet VARCHAR(20), NgayGui DATETIME2(0),
 NgayDuyet DATETIME2(0), LyDoTraLai NVARCHAR(500),
 DaDieuChinh BIT NOT NULL DEFAULT 0,
 CONSTRAINT FK_KK_NV FOREIGN KEY(MaNV) REFERENCES dbo.NhanVien(MaNV),
 CONSTRAINT FK_KK_NVDuyet FOREIGN KEY(MaNVDuyet) REFERENCES dbo.NhanVien(MaNV),
 CONSTRAINT CK_KK_TT CHECK(TrangThai IN(N'Nhap',N'ChoDuyet',N'DaDuyet',N'YeuCauKiemTraLai')));

CREATE TABLE dbo.ChiTietKiemKe(
 MaCTKK VARCHAR(20) PRIMARY KEY, SoLuongHeThong INT NOT NULL,
 SoLuongThucTe INT NOT NULL, ChenhLech INT NOT NULL, TinhTrang NVARCHAR(50) NOT NULL,
 MaPhieuKiemKe VARCHAR(20) NOT NULL, MaLo VARCHAR(20) NOT NULL,
 NguyenNhanChenhLech NVARCHAR(500), GhiChu NVARCHAR(500),
 CONSTRAINT FK_CTKK_KK FOREIGN KEY(MaPhieuKiemKe) REFERENCES dbo.PhieuKiemKe(MaPhieuKiemKe),
 CONSTRAINT FK_CTKK_Lo FOREIGN KEY(MaLo) REFERENCES dbo.LoThuoc(MaLo),
 CONSTRAINT UQ_CTKK_KK_Lo UNIQUE(MaPhieuKiemKe,MaLo),
 CONSTRAINT CK_CTKK_SL CHECK(SoLuongHeThong>=0 AND SoLuongThucTe>=0),
 CONSTRAINT CK_CTKK_CL CHECK(ChenhLech=SoLuongThucTe-SoLuongHeThong));

CREATE TABLE dbo.LichSuDieuChinhTonKho(
 MaLichSu BIGINT IDENTITY(1,1) PRIMARY KEY, MaLo VARCHAR(20) NOT NULL,
 MaNV VARCHAR(20) NOT NULL, MaPhieuKiemKe VARCHAR(20),
 SoLuongTruoc INT NOT NULL, SoLuongSau INT NOT NULL, ChenhLech INT NOT NULL,
 LyDo NVARCHAR(500) NOT NULL, NgayDieuChinh DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
 CONSTRAINT FK_LSDK_Lo FOREIGN KEY(MaLo) REFERENCES dbo.LoThuoc(MaLo),
 CONSTRAINT FK_LSDK_NV FOREIGN KEY(MaNV) REFERENCES dbo.NhanVien(MaNV),
 CONSTRAINT FK_LSDK_KK FOREIGN KEY(MaPhieuKiemKe) REFERENCES dbo.PhieuKiemKe(MaPhieuKiemKe),
 CONSTRAINT CK_LSDK_SL CHECK(SoLuongTruoc>=0 AND SoLuongSau>=0),
 CONSTRAINT CK_LSDK_CL CHECK(ChenhLech=SoLuongSau-SoLuongTruoc));
GO

CREATE INDEX IX_LoThuoc_FEFO ON dbo.LoThuoc(MaThuoc,TrangThai,HanSuDung);
CREATE INDEX IX_HoaDon_NgayLap ON dbo.HoaDon(NgayLap);
CREATE INDEX IX_PhieuNhap_NgayNhap ON dbo.PhieuNhap(NgayNhap);
CREATE INDEX IX_PhieuKK_TrangThai ON dbo.PhieuKiemKe(TrangThai,NgayKiemKe);
CREATE INDEX IX_PhieuTN_Ngay ON dbo.PhieuTiepNhan(NgayTiepNhan);
GO

/* DU LIEU MAU: du lieu ton kho la so du hien tai; chung tu da xac nhan
   la lich su demo, khong tu dong chay lai toan bo bien dong lich su. */
INSERT dbo.NhaCungCap VALUES
('NCC001',N'Công ty Dược Hậu Giang',N'Cần Thơ','02923891000','contact@dhgpharma.com.vn'),
('NCC002',N'Công ty CP Dược phẩm Imexpharm',N'Đồng Tháp','02773851000','info@imexpharm.com'),
('NCC003',N'Công ty CP Traphaco',N'Hà Nội','02436815000','info@traphaco.com.vn');

INSERT dbo.Thuoc(MaThuoc,TenThuoc,HamLuong,DangBaoChe,DonViTinh,DonGiaBan,NhaSanXuat,TacDung,TacDungPhu,LaThuocKeDon) VALUES
('THUOC001',N'Paracetamol 500mg',N'500mg',N'Viên nén',N'Viên',1000,N'DHG Pharma',N'Hỗ trợ giảm đau, hạ sốt',N'Có thể gây khó chịu tiêu hóa',0),
('THUOC002',N'Amoxicillin 500mg',N'500mg',N'Viên nang',N'Viên',2500,N'Imexpharm',N'Kháng sinh theo chỉ định',N'Có thể gây dị ứng hoặc rối loạn tiêu hóa',1),
('THUOC003',N'Vitamin C 500mg',N'500mg',N'Viên nén',N'Viên',1500,N'Traphaco',N'Bổ sung vitamin C',N'Có thể gây khó chịu tiêu hóa',0),
('THUOC004',N'Cetirizine 10mg',N'10mg',N'Viên nén',N'Viên',2000,N'DHG Pharma',N'Hỗ trợ giảm triệu chứng dị ứng',N'Có thể gây buồn ngủ',0),
('THUOC005',N'Omeprazole 20mg',N'20mg',N'Viên nang',N'Viên',3000,N'Imexpharm',N'Giảm tiết acid dạ dày',N'Có thể gây đau đầu',1),
('THUOC006',N'Nước muối sinh lý 0,9%',N'0,9%',N'Dung dịch',N'Chai',8000,N'Traphaco',N'Làm sạch, vệ sinh',N'Có thể gây kích ứng nhẹ',0);

INSERT dbo.NhanVien VALUES
('NV001',N'Nguyễn Minh Anh','0901000001',N'QuanLy',N'DangLam'),
('NV002',N'Trần Quốc Bảo','0901000002',N'NhanVienKho',N'DangLam'),
('NV003',N'Lê Thị Ngọc','0901000003',N'NhanVienBanHang',N'DangLam'),
('NV004',N'Phạm Hoàng Nam','0901000004',N'DuocSi',N'DangLam');
INSERT dbo.TaiKhoan(MaTaiKhoan,TenDangNhap,MatKhauHash,MaNV) VALUES
('TK001','admin',N'PBKDF2$100000$gv+vwZ7Al3aK7LydsKC4KA==$f79slxkS9CXeiCPMT42+WWz1rITWp9Kb/XZwQ+/w5lg=','NV001'),
('TK002','kho01',N'PBKDF2$100000$amEycCx3XtHz3SrYeDYXkw==$11c946w7BWfvsPXzOYZP59vgyXdvjL+Kz3HhOKPpFYc=','NV002'),
('TK003','banhang01',N'PBKDF2$100000$snpaJmeOp5qfN31Jfm1zIg==$F51014t6r/sZbm+5SJtK9nAugI+NMjizD1GshxcEooU=','NV003'),
('TK004','duocsi01',N'PBKDF2$100000$DbfSUn9ccn7f8lQSXYxftA==$X63Lw6HHoniXRrmRz8/ScS6meCMun7p/XhWgb8k3Lf4=','NV004');
INSERT dbo.KhachHang VALUES
('KH001',N'Nguyễn Thị Lan','0912000001',N'Quận 1, TP.HCM'),
('KH002',N'Trần Văn Minh','0912000002',N'Quận 3, TP.HCM'),
('KH003',N'Lê Hoàng Yến','0912000003',N'Quận 7, TP.HCM'),
('KH004',N'Phạm Gia Huy','0912000004',N'Thủ Đức, TP.HCM'),
('KH005',N'Khách lẻ',NULL,NULL);
INSERT dbo.LoThuoc(MaLo,SoLo,HanSuDung,SoLuongTon,TrangThai,MaThuoc,ViTriLuuTru) VALUES
('LO001','PARA-2401','2027-06-30',120,N'DangBan','THUOC001',N'Tủ A - Kệ 1'),
('LO002','PARA-2402','2027-12-31',80,N'DangBan','THUOC001',N'Tủ A - Kệ 1'),
('LO003','AMOX-2401','2027-03-31',60,N'DangBan','THUOC002',N'Tủ B - Kệ 1'),
('LO004','VITC-2401','2028-01-31',150,N'DangBan','THUOC003',N'Tủ A - Kệ 2'),
('LO005','CETI-2401','2027-09-30',75,N'DangBan','THUOC004',N'Tủ B - Kệ 2'),
('LO006','OMEP-2401','2027-05-31',45,N'DangBan','THUOC005',N'Tủ B - Kệ 3'),
('LO007','NS-2401','2028-02-29',90,N'DangBan','THUOC006',N'Tủ C - Kệ 1'),
('LO008','AMOX-OLD','2026-10-31',0,N'HetHan','THUOC002',N'Tủ cách ly');

INSERT dbo.PhieuNhap(MaPhieuNhap,NgayNhap,TongTien,TrangThai,MaNCC,MaNV,SoChungTu,GhiChu) VALUES
('PN001','2026-10-01',280000,N'DaXacNhan','NCC001','NV002',N'HDN-001',N'Phiếu nhập mẫu đã xác nhận'),
('PN002','2026-10-05',186000,N'DaXacNhan','NCC002','NV002',N'HDN-002',N'Nhập thuốc theo lô'),
('PN003','2026-10-10',364000,N'DaXacNhan','NCC003','NV002',N'HDN-003',N'Nhập vật tư và vitamin'),
('PN004','2026-12-01',0,N'ChoXacNhan','NCC001','NV002',N'HDN-004',N'Phiếu mẫu để thử stored procedure');
INSERT dbo.ChiTietPhieuNhap VALUES
('CTPN001',200,600,120000,'PN001','THUOC001','LO001'),
('CTPN002',100,1600,160000,'PN001','THUOC002','LO003'),
('CTPN003',100,900,90000,'PN002','THUOC003','LO004'),
('CTPN004',80,1200,96000,'PN002','THUOC004','LO005'),
('CTPN005',60,1900,114000,'PN003','THUOC005','LO006'),
('CTPN006',50,5000,250000,'PN003','THUOC006','LO007'),
('CTPN007',20,600,12000,'PN004','THUOC001','LO002');

INSERT dbo.PhieuTiepNhan(MaPhieuTiepNhan,NgayTiepNhan,NoiDungYeuCau,TrangThai,MaKH,MaNV,GhiChu) VALUES
('TN001','2026-11-01 08:30',N'Khách cần thuốc giảm đau, hạ sốt',N'DaLapHoaDon','KH001','NV003',N'Đã xác nhận nhu cầu'),
('TN002','2026-11-02 09:15',N'Khách cung cấp đơn thuốc',N'DaLapHoaDon','KH002','NV004',N'Có đơn thuốc'),
('TN003','2026-11-03 10:00',N'Khách cần vitamin và nước muối sinh lý',N'DaXacNhan','KH003','NV003',N'Đã xác nhận danh sách thuốc'),
('TN004','2026-12-05 14:00',N'Khách hỏi mua thuốc',N'DangTiepNhan','KH004','NV003',N'Dữ liệu mẫu để thử tiếp nhận');
INSERT dbo.ChiTietPhieuTiepNhan(MaCTTiepNhan,MaPhieuTiepNhan,MaThuoc,SoLuongYeuCau,GhiChu) VALUES
('CTTN001','TN001','THUOC001',10,N'Paracetamol'),
('CTTN002','TN002','THUOC002',10,N'Theo đơn thuốc'),
('CTTN003','TN002','THUOC005',10,N'Theo đơn thuốc'),
('CTTN004','TN003','THUOC003',20,N'Vitamin C'),
('CTTN005','TN003','THUOC006',2,N'Nước muối sinh lý'),
('CTTN006','TN004','THUOC004',5,N'Đang tiếp nhận');
INSERT dbo.DonThuoc(MaDonThuoc,SoDonThuoc,NgayKeDon,BacSiKeDon,CoSoKham,MaPhieuTiepNhan,GhiChu,TrangThai) VALUES
('DT001',N'DT-2026-001','2026-10-31',N'BS. Nguyễn Văn A',N'Phòng khám đa khoa A','TN002',N'Đơn thuốc mẫu',N'DaXacMinh');
INSERT dbo.ChiTietDonThuoc VALUES
('CTDT001','DT001','THUOC002',N'500mg',10,N'1 viên/lần',N'Theo chỉ định',N'5 ngày',N'Sử dụng theo đơn'),
('CTDT002','DT001','THUOC005',N'20mg',10,N'1 viên/lần',N'1 lần/ngày',N'10 ngày',N'Sử dụng theo đơn');

INSERT dbo.HoaDon(MaHoaDon,NgayLap,TongTien,TrangThai,MaKH,MaNV,MaPhieuTiepNhan) VALUES
('HD001','2026-11-01 08:45',10000,N'DaThanhToan','KH001','NV003','TN001'),
('HD002','2026-11-02 09:30',55000,N'DaThanhToan','KH002','NV004','TN002');
INSERT dbo.ChiTietHoaDon VALUES
('CTHD001',10,1000,10000,'HD001','THUOC001','LO001'),
('CTHD002',10,2500,25000,'HD002','THUOC002','LO003'),
('CTHD003',10,3000,30000,'HD002','THUOC005','LO006');
INSERT dbo.ThanhToan VALUES
('TT001','2026-11-01 08:46',N'TienMat',10000,N'ThanhCong','HD001'),
('TT002','2026-11-02 09:31',N'ChuyenKhoan',55000,N'ThanhCong','HD002');

INSERT dbo.PhieuKiemKe(MaPhieuKiemKe,NgayKiemKe,TrangThai,GhiChu,MaNV,MaNVDuyet,NgayGui,NgayDuyet,LyDoTraLai,DaDieuChinh) VALUES
('KK001','2026-11-15',N'DaDuyet',N'Kiểm kê định kỳ tháng 11','NV002','NV001','2026-11-15 16:00','2026-11-16 08:00',NULL,0),
('KK002','2026-11-20',N'YeuCauKiemTraLai',N'Kiểm tra lại số lượng lô','NV002','NV001','2026-11-20 16:00','2026-11-21 08:00',N'Cần đối chiếu lại số lượng thực tế',0),
('KK003','2026-12-05',N'ChoDuyet',N'Phiếu mẫu chờ duyệt','NV002',NULL,'2026-12-05 16:00',NULL,NULL,0);
INSERT dbo.ChiTietKiemKe VALUES
('CTKK001',120,118,-2,N'Tot','KK001','LO001',N'Chưa xác định',N'Chênh lệch giảm 2'),
('CTKK002',60,60,0,N'Tot','KK001','LO003',NULL,N'Khớp số lượng'),
('CTKK003',150,152,2,N'Tot','KK001','LO004',N'Sai sót nhập liệu',N'Chênh lệch tăng 2'),
('CTKK004',75,75,0,N'Tot','KK002','LO005',NULL,N'Khớp số lượng'),
('CTKK005',45,43,-2,N'Tot','KK002','LO006',N'Cần kiểm tra chứng từ xuất',N'Yêu cầu kiểm tra lại'),
('CTKK006',80,80,0,N'Tot','KK003','LO002',NULL,N'Kiểm kê mẫu'),
('CTKK007',90,90,0,N'Tot','KK003','LO007',NULL,N'Kiểm kê mẫu');
INSERT dbo.LichSuDieuChinhTonKho(MaLo,MaNV,MaPhieuKiemKe,SoLuongTruoc,SoLuongSau,ChenhLech,LyDo,NgayDieuChinh) VALUES
('LO001','NV002',NULL,122,120,-2,N'Điều chỉnh mẫu trước thời điểm lưu dữ liệu demo','2026-10-20'),
('LO004','NV002',NULL,148,150,2,N'Điều chỉnh mẫu trước thời điểm lưu dữ liệu demo','2026-10-20');
GO

/* Table-valued parameter cho danh sach thuoc tiep nhan */
CREATE TYPE dbo.TVP_ChiTietTiepNhan AS TABLE(
 MaThuoc VARCHAR(20) NOT NULL, SoLuongYeuCau INT NOT NULL, GhiChu NVARCHAR(300));
GO

/* SP 1: Xac nhan phieu nhap, kiem tra lo va cong ton kho */
CREATE OR ALTER PROCEDURE dbo.sp_XacNhanPhieuNhap @MaPhieuNhap VARCHAR(20)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  IF NOT EXISTS(SELECT 1 FROM dbo.PhieuNhap WITH(UPDLOCK,HOLDLOCK) WHERE MaPhieuNhap=@MaPhieuNhap AND TrangThai=N'ChoXacNhan')
   THROW 51001,N'Phiếu nhập không tồn tại hoặc không ở trạng thái chờ xác nhận.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap=@MaPhieuNhap)
   THROW 51002,N'Phiếu nhập chưa có chi tiết thuốc.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap=@MaPhieuNhap
            AND (SoLuongNhap<=0 OR DonGiaNhap<0 OR ThanhTien<>SoLuongNhap*DonGiaNhap))
   THROW 51004,N'Chi tiết phiếu nhập có số lượng, đơn giá hoặc thành tiền không hợp lệ.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietPhieuNhap c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc
            WHERE c.MaPhieuNhap=@MaPhieuNhap AND t.TrangThai<>N'DangKinhDoanh')
   THROW 51005,N'Phiếu nhập có thuốc đã ngừng kinh doanh.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietPhieuNhap c JOIN dbo.LoThuoc l WITH(UPDLOCK,HOLDLOCK) ON l.MaLo=c.MaLo AND l.MaThuoc=c.MaThuoc
            WHERE c.MaPhieuNhap=@MaPhieuNhap AND (l.TrangThai<>N'DangBan' OR l.HanSuDung<=CAST(GETDATE() AS DATE)))
   THROW 51003,N'Lô thuốc không hợp lệ, đã hết hạn hoặc không ở trạng thái được nhập.',1;
  UPDATE l SET SoLuongTon=SoLuongTon+x.TongSL
  FROM dbo.LoThuoc l JOIN(SELECT MaLo,SUM(SoLuongNhap) TongSL FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap=@MaPhieuNhap GROUP BY MaLo)x ON x.MaLo=l.MaLo;
  UPDATE dbo.PhieuNhap SET TongTien=(SELECT SUM(ThanhTien) FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap=@MaPhieuNhap),TrangThai=N'DaXacNhan'
  WHERE MaPhieuNhap=@MaPhieuNhap;
  COMMIT; SELECT N'Xác nhận phiếu nhập thành công.' ThongBao;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH
END;
GO
/* SP 2: Gui phieu kiem ke lan dau hoac gui lai sau khi bi tra */
CREATE OR ALTER PROCEDURE dbo.sp_GuiPhieuKiemKe @MaPhieuKiemKe VARCHAR(20)
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.ChiTietKiemKe WHERE MaPhieuKiemKe=@MaPhieuKiemKe)
  THROW 51101,N'Phiếu kiểm kê chưa có chi tiết.',1;
 IF EXISTS(SELECT 1 FROM dbo.ChiTietKiemKe WHERE MaPhieuKiemKe=@MaPhieuKiemKe
           AND (SoLuongThucTe<0 OR TinhTrang NOT IN(N'Tot',N'HuHong',N'HetHan') OR ChenhLech<>SoLuongThucTe-SoLuongHeThong))
  THROW 51103,N'Phiếu kiểm kê còn dòng có số lượng hoặc tình trạng không hợp lệ.',1;
 UPDATE dbo.PhieuKiemKe SET TrangThai=N'ChoDuyet',NgayGui=SYSDATETIME(),MaNVDuyet=NULL,NgayDuyet=NULL,LyDoTraLai=NULL
 WHERE MaPhieuKiemKe=@MaPhieuKiemKe AND TrangThai IN(N'Nhap',N'YeuCauKiemTraLai') AND DaDieuChinh=0;
 IF @@ROWCOUNT=0 THROW 51102,N'Phiếu không ở trạng thái Nháp/Yêu cầu kiểm tra lại hoặc đã điều chỉnh.',1;
 SELECT N'Đã gửi phiếu kiểm kê chờ quản lý duyệt.' ThongBao;
END;
GO

/* SP 3: Quan ly duyet hoac yeu cau kiem tra lai */
CREATE OR ALTER PROCEDURE dbo.sp_DuyetPhieuKiemKe
 @MaPhieuKiemKe VARCHAR(20), @MaNVDuyet VARCHAR(20),
 @KetQua NVARCHAR(30), @LyDoTraLai NVARCHAR(500)=NULL
AS
BEGIN
 SET NOCOUNT ON;
 IF NOT EXISTS(SELECT 1 FROM dbo.NhanVien WHERE MaNV=@MaNVDuyet AND VaiTro=N'QuanLy' AND TrangThai=N'DangLam')
  THROW 51201,N'Nhân viên không có quyền quản lý.',1;
 IF @KetQua NOT IN(N'DaDuyet',N'YeuCauKiemTraLai') THROW 51202,N'Kết quả duyệt không hợp lệ.',1;
 IF @KetQua=N'YeuCauKiemTraLai' AND NULLIF(LTRIM(RTRIM(@LyDoTraLai)),N'') IS NULL
  THROW 51203,N'Phải nhập lý do yêu cầu kiểm tra lại.',1;
 UPDATE dbo.PhieuKiemKe SET TrangThai=@KetQua,MaNVDuyet=@MaNVDuyet,NgayDuyet=SYSDATETIME(),
  LyDoTraLai=CASE WHEN @KetQua=N'YeuCauKiemTraLai' THEN @LyDoTraLai ELSE NULL END
 WHERE MaPhieuKiemKe=@MaPhieuKiemKe AND TrangThai=N'ChoDuyet' AND DaDieuChinh=0;
 IF @@ROWCOUNT=0 THROW 51204,N'Phiếu không tồn tại, chưa gửi duyệt hoặc đã được xử lý.',1;
 SELECT N'Cập nhật kết quả kiểm kê thành công.' ThongBao;
END;
GO

/* SP 4: Dieu chinh ton kho theo phieu da duyet; thay the thu tuc hoan tat kiem ke cu */
CREATE OR ALTER PROCEDURE dbo.sp_DieuChinhTonKho
 @MaPhieuKiemKe VARCHAR(20), @MaNVThucHien VARCHAR(20)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  IF NOT EXISTS(SELECT 1 FROM dbo.NhanVien WHERE MaNV=@MaNVThucHien AND VaiTro IN(N'QuanLy',N'NhanVienKho') AND TrangThai=N'DangLam')
   THROW 51301,N'Nhân viên không có quyền điều chỉnh tồn kho.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.PhieuKiemKe WITH(UPDLOCK,HOLDLOCK) WHERE MaPhieuKiemKe=@MaPhieuKiemKe AND TrangThai=N'DaDuyet' AND DaDieuChinh=0)
   THROW 51302,N'Phiếu chưa được duyệt hoặc đã điều chỉnh trước đó.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietKiemKe c JOIN dbo.LoThuoc l WITH(UPDLOCK,HOLDLOCK) ON l.MaLo=c.MaLo
            WHERE c.MaPhieuKiemKe=@MaPhieuKiemKe AND l.SoLuongTon<>c.SoLuongHeThong)
   THROW 51303,N'Tồn kho đã thay đổi sau khi lập phiếu. Cần kiểm tra lại.',1;
  INSERT dbo.LichSuDieuChinhTonKho(MaLo,MaNV,MaPhieuKiemKe,SoLuongTruoc,SoLuongSau,ChenhLech,LyDo)
  SELECT c.MaLo,@MaNVThucHien,@MaPhieuKiemKe,l.SoLuongTon,c.SoLuongThucTe,c.SoLuongThucTe-l.SoLuongTon,
         COALESCE(c.NguyenNhanChenhLech,N'Điều chỉnh theo phiếu kiểm kê đã duyệt')
  FROM dbo.ChiTietKiemKe c JOIN dbo.LoThuoc l ON l.MaLo=c.MaLo
  WHERE c.MaPhieuKiemKe=@MaPhieuKiemKe AND c.SoLuongThucTe<>l.SoLuongTon;
  UPDATE l SET SoLuongTon=c.SoLuongThucTe FROM dbo.LoThuoc l JOIN dbo.ChiTietKiemKe c ON c.MaLo=l.MaLo
  WHERE c.MaPhieuKiemKe=@MaPhieuKiemKe;
  /* Đồng bộ trạng thái lô theo tình trạng thực tế; tình trạng Tốt KHÔNG tự chuyển lô về Đang bán */
  UPDATE l SET TrangThai=CASE
    WHEN c.TinhTrang=N'HuHong' THEN N'HuHong'
    WHEN c.TinhTrang=N'HetHan' OR l.HanSuDung<=CAST(GETDATE() AS DATE)
         THEN CASE WHEN l.TrangThai=N'HuHong' THEN l.TrangThai ELSE N'HetHan' END
    ELSE l.TrangThai END
  FROM dbo.LoThuoc l JOIN dbo.ChiTietKiemKe c ON c.MaLo=l.MaLo
  WHERE c.MaPhieuKiemKe=@MaPhieuKiemKe;
  UPDATE dbo.PhieuKiemKe SET DaDieuChinh=1 WHERE MaPhieuKiemKe=@MaPhieuKiemKe;
  COMMIT; SELECT N'Điều chỉnh tồn kho thành công.' ThongBao;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH
END;
GO
/* SP 5: Tiep nhan khach hang kem danh sach nhieu thuoc */
CREATE OR ALTER PROCEDURE dbo.sp_TiepNhanKhachHang
 @MaPhieuTiepNhan VARCHAR(20), @MaKH VARCHAR(20)=NULL, @MaNV VARCHAR(20),
 @NoiDungYeuCau NVARCHAR(1000)=NULL, @ChiTiet dbo.TVP_ChiTietTiepNhan READONLY
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  IF NOT EXISTS(SELECT 1 FROM dbo.NhanVien WHERE MaNV=@MaNV AND TrangThai=N'DangLam') THROW 51401,N'Nhân viên tiếp nhận không hợp lệ.',1;
  IF @MaKH IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.KhachHang WHERE MaKH=@MaKH) THROW 51402,N'Không tìm thấy khách hàng.',1;
  IF NOT EXISTS(SELECT 1 FROM @ChiTiet) THROW 51403,N'Phiếu tiếp nhận phải có ít nhất một thuốc.',1;
  IF EXISTS(SELECT 1 FROM @ChiTiet WHERE SoLuongYeuCau<=0) THROW 51404,N'Số lượng yêu cầu phải lớn hơn 0.',1;
  IF EXISTS(SELECT 1 FROM @ChiTiet x LEFT JOIN dbo.Thuoc t ON t.MaThuoc=x.MaThuoc WHERE t.MaThuoc IS NULL OR t.TrangThai<>N'DangKinhDoanh')
   THROW 51405,N'Có thuốc không tồn tại hoặc đã ngừng kinh doanh.',1;
  INSERT dbo.PhieuTiepNhan(MaPhieuTiepNhan,NoiDungYeuCau,TrangThai,MaKH,MaNV)
  VALUES(@MaPhieuTiepNhan,@NoiDungYeuCau,N'DaXacNhan',@MaKH,@MaNV);
  INSERT dbo.ChiTietPhieuTiepNhan(MaCTTiepNhan,MaPhieuTiepNhan,MaThuoc,SoLuongYeuCau,GhiChu)
  SELECT CONCAT('TNCT',RIGHT(REPLACE(CONVERT(VARCHAR(36),NEWID()),'-',''),16)),@MaPhieuTiepNhan,MaThuoc,SoLuongYeuCau,GhiChu FROM @ChiTiet;
  COMMIT; SELECT @MaPhieuTiepNhan MaPhieuTiepNhan,N'Tiếp nhận khách hàng thành công.' ThongBao;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH
END;
GO

/* SP 6: Lap hoa don tu phieu tiep nhan, xuat lo theo FEFO */
CREATE OR ALTER PROCEDURE dbo.sp_LapHoaDon
 @MaPhieuTiepNhan VARCHAR(20), @MaNV VARCHAR(20), @MaHoaDon VARCHAR(20) OUTPUT
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @MaThuoc VARCHAR(20),@SoLuongCan INT,@ConCan INT,@MaLo VARCHAR(20),@Ton INT,@Lay INT,
         @DonGia DECIMAL(18,2),@Tong DECIMAL(18,2)=0,@MaCTHD VARCHAR(20);
 BEGIN TRY
  BEGIN TRAN;
  IF NOT EXISTS(SELECT 1 FROM dbo.PhieuTiepNhan WITH(UPDLOCK,HOLDLOCK) WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan AND TrangThai=N'DaXacNhan')
   THROW 51501,N'Phiếu tiếp nhận chưa xác nhận hoặc không tồn tại.',1;
  IF EXISTS(SELECT 1 FROM dbo.HoaDon WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan) THROW 51502,N'Phiếu tiếp nhận đã được lập hóa đơn.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc
   WHERE c.MaPhieuTiepNhan=@MaPhieuTiepNhan AND t.LaThuocKeDon=1 AND NOT EXISTS(
    SELECT 1 FROM dbo.DonThuoc d JOIN dbo.ChiTietDonThuoc dd ON dd.MaDonThuoc=d.MaDonThuoc
    WHERE d.MaPhieuTiepNhan=@MaPhieuTiepNhan AND dd.MaThuoc=c.MaThuoc))
   THROW 51503,N'Có thuốc kê đơn nhưng chưa có thông tin đơn thuốc tương ứng.',1;
  SET @MaHoaDon=CONCAT('HD',RIGHT(REPLACE(CONVERT(VARCHAR(36),NEWID()),'-',''),18));
  INSERT dbo.HoaDon(MaHoaDon,TongTien,TrangThai,MaKH,MaNV,MaPhieuTiepNhan)
  SELECT @MaHoaDon,0,N'ChoThanhToan',MaKH,@MaNV,MaPhieuTiepNhan FROM dbo.PhieuTiepNhan WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan;
  DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT MaThuoc,SoLuongYeuCau FROM dbo.ChiTietPhieuTiepNhan WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan ORDER BY MaThuoc;
  OPEN cur; FETCH NEXT FROM cur INTO @MaThuoc,@SoLuongCan;
  WHILE @@FETCH_STATUS=0
  BEGIN
   SET @ConCan=@SoLuongCan; SELECT @DonGia=DonGiaBan FROM dbo.Thuoc WHERE MaThuoc=@MaThuoc;
   WHILE @ConCan>0
   BEGIN
    SET @MaLo=NULL; SET @Ton=0;
    SELECT TOP(1) @MaLo=MaLo,@Ton=SoLuongTon FROM dbo.LoThuoc WITH(UPDLOCK,ROWLOCK)
    WHERE MaThuoc=@MaThuoc AND TrangThai=N'DangBan' AND HanSuDung>CAST(GETDATE() AS DATE) AND SoLuongTon>0
    ORDER BY HanSuDung,MaLo;
    IF @MaLo IS NULL THROW 51504,N'Tồn kho không đủ hoặc không còn lô hợp lệ để bán.',1;
    SET @Lay=CASE WHEN @Ton>=@ConCan THEN @ConCan ELSE @Ton END;
    SET @MaCTHD=CONCAT('CT',RIGHT(REPLACE(CONVERT(VARCHAR(36),NEWID()),'-',''),18));
    INSERT dbo.ChiTietHoaDon VALUES(@MaCTHD,@Lay,@DonGia,@Lay*@DonGia,@MaHoaDon,@MaThuoc,@MaLo);
    SET @Tong+=@Lay*@DonGia; SET @ConCan-=@Lay;
   END;
   FETCH NEXT FROM cur INTO @MaThuoc,@SoLuongCan;
  END;
  CLOSE cur; DEALLOCATE cur;
  UPDATE dbo.HoaDon SET TongTien=@Tong WHERE MaHoaDon=@MaHoaDon;
  UPDATE dbo.PhieuTiepNhan SET TrangThai=N'DaLapHoaDon' WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan;
  COMMIT; SELECT @MaHoaDon MaHoaDon,@Tong TongTien,N'Lập hóa đơn thành công, chờ thanh toán.' ThongBao;
 END TRY BEGIN CATCH
  IF CURSOR_STATUS('local','cur')>=0 CLOSE cur;
  IF CURSOR_STATUS('local','cur')>-3 DEALLOCATE cur;
  IF @@TRANCOUNT>0 ROLLBACK; THROW;
 END CATCH
END;
GO

/* SP 7: Xac nhan thanh toan, chi tru ton khi thanh toan thanh cong */
CREATE OR ALTER PROCEDURE dbo.sp_XacNhanThanhToan
 @MaHoaDon VARCHAR(20), @MaThanhToan VARCHAR(20), @PhuongThuc NVARCHAR(30), @SoTien DECIMAL(18,2)
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @TongTien DECIMAL(18,2),@TrangThai NVARCHAR(30);
  SELECT @TongTien=TongTien,@TrangThai=TrangThai FROM dbo.HoaDon WITH(UPDLOCK,HOLDLOCK) WHERE MaHoaDon=@MaHoaDon;
  IF @TongTien IS NULL THROW 51601,N'Không tìm thấy hóa đơn.',1;
  IF @TrangThai<>N'ChoThanhToan' THROW 51602,N'Hóa đơn không ở trạng thái chờ thanh toán.',1;
  IF @PhuongThuc NOT IN(N'TienMat',N'ChuyenKhoan') THROW 51603,N'Phương thức thanh toán không hợp lệ.',1;
  IF @SoTien<>@TongTien THROW 51604,N'Số tiền thanh toán phải đúng bằng tổng tiền hóa đơn.',1;
  IF EXISTS(SELECT 1 FROM(SELECT MaLo,SUM(SoLuong) SL FROM dbo.ChiTietHoaDon WHERE MaHoaDon=@MaHoaDon GROUP BY MaLo)x
   JOIN dbo.LoThuoc l WITH(UPDLOCK,HOLDLOCK) ON l.MaLo=x.MaLo
   WHERE l.SoLuongTon<x.SL OR l.TrangThai<>N'DangBan' OR l.HanSuDung<=CAST(GETDATE() AS DATE))
   THROW 51605,N'Lô thuốc không đủ tồn kho hoặc không còn điều kiện bán.',1;
  INSERT dbo.ThanhToan(MaThanhToan,PhuongThuc,SoTien,TrangThai,MaHoaDon)
  VALUES(@MaThanhToan,@PhuongThuc,@SoTien,N'ThanhCong',@MaHoaDon);
  UPDATE l SET SoLuongTon=SoLuongTon-x.SL FROM dbo.LoThuoc l
  JOIN(SELECT MaLo,SUM(SoLuong) SL FROM dbo.ChiTietHoaDon WHERE MaHoaDon=@MaHoaDon GROUP BY MaLo)x ON x.MaLo=l.MaLo;
  UPDATE dbo.HoaDon SET TrangThai=N'DaThanhToan' WHERE MaHoaDon=@MaHoaDon;
  COMMIT; SELECT N'Thanh toán thành công; hóa đơn đã xác nhận và tồn kho đã giảm.' ThongBao;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH
END;
GO

/* View phuc vu bao cao */
CREATE OR ALTER VIEW dbo.v_TonKho AS
SELECT t.MaThuoc,t.TenThuoc,t.HamLuong,t.DonViTinh,l.MaLo,l.SoLo,l.HanSuDung,l.SoLuongTon,l.ViTriLuuTru,l.TrangThai
FROM dbo.Thuoc t JOIN dbo.LoThuoc l ON l.MaThuoc=t.MaThuoc;
GO
CREATE OR ALTER VIEW dbo.v_DoanhThu AS
SELECT CAST(NgayLap AS DATE) Ngay,COUNT(*) SoHoaDon,SUM(TongTien) TongDoanhThu
FROM dbo.HoaDon WHERE TrangThai=N'DaThanhToan' GROUP BY CAST(NgayLap AS DATE);
GO
CREATE OR ALTER VIEW dbo.v_ThuocCanTheoDoiHanSuDung AS
SELECT t.MaThuoc,t.TenThuoc,l.MaLo,l.SoLo,l.HanSuDung,l.SoLuongTon,
 DATEDIFF(DAY,CAST(GETDATE() AS DATE),l.HanSuDung) SoNgayConLai
FROM dbo.Thuoc t JOIN dbo.LoThuoc l ON l.MaThuoc=t.MaThuoc
WHERE l.SoLuongTon>0 AND l.HanSuDung<=DATEADD(DAY,90,CAST(GETDATE() AS DATE));
GO

/* ===== PHAN BO SUNG V6 - GIU NGUYEN TOAN BO SQL GOC PHIA TREN =====
CANH BAO: Chay tu dau file se DROP bang va xoa du lieu cu.
Neu da co database, chi chon tu dong USE QuanLyNhaThuoc ngay sau chu thich nay den het file va Execute.
Sao luu database truoc khi chay. Du lieu bo sung chi dung cho demo.
*/

/* CapNhat_NghiepVu_V4.sql */
-- CHAY TREN DATABASE DO AN SAU KHI SAO LUU. Khong xoa bang hay du lieu.
USE QuanLyNhaThuoc;
GO
CREATE OR ALTER PROCEDURE dbo.sp_LapHoaDon
 @MaPhieuTiepNhan VARCHAR(20), @MaNV VARCHAR(20), @MaHoaDon VARCHAR(20) OUTPUT
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 DECLARE @MaThuoc VARCHAR(20),@SoLuongCan INT,@ConCan INT,@MaLo VARCHAR(20),@Ton INT,@Lay INT,
         @DonGia DECIMAL(18,2),@Tong DECIMAL(18,2)=0,@MaCTHD VARCHAR(20);
 BEGIN TRY
  BEGIN TRAN;
  IF NOT EXISTS(SELECT 1 FROM dbo.PhieuTiepNhan WITH(UPDLOCK,HOLDLOCK) WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan AND TrangThai=N'DaXacNhan')
   THROW 51501,N'Phiếu tiếp nhận chưa xác nhận hoặc không tồn tại.',1;
  IF EXISTS(SELECT 1 FROM dbo.HoaDon WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan) THROW 51502,N'Phiếu tiếp nhận đã được lập hóa đơn.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.NhanVien WHERE MaNV=@MaNV AND TrangThai=N'DangLam' AND VaiTro IN(N'QuanLy',N'NhanVienBanHang',N'DuocSi')) THROW 51505,N'Nhân viên không có quyền bán thuốc.',1;
  IF NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTiepNhan WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan) THROW 51506,N'Phiếu không có thuốc.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaPhieuTiepNhan=@MaPhieuTiepNhan AND t.TrangThai<>N'DangKinhDoanh') THROW 51507,N'Có thuốc đã ngừng kinh doanh.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc
   WHERE c.MaPhieuTiepNhan=@MaPhieuTiepNhan AND t.LaThuocKeDon=1 AND NOT EXISTS(
    SELECT 1 FROM dbo.DonThuoc d JOIN dbo.ChiTietDonThuoc dd ON dd.MaDonThuoc=d.MaDonThuoc
    WHERE d.MaPhieuTiepNhan=@MaPhieuTiepNhan AND d.TrangThai=N'DaXacMinh' AND dd.MaThuoc=c.MaThuoc AND dd.SoLuong>=c.SoLuongYeuCau))
   THROW 51503,N'Có thuốc kê đơn nhưng chưa có thông tin đơn thuốc tương ứng.',1;
  SET @MaHoaDon=CONCAT('HD',RIGHT(REPLACE(CONVERT(VARCHAR(36),NEWID()),'-',''),18));
  INSERT dbo.HoaDon(MaHoaDon,TongTien,TrangThai,MaKH,MaNV,MaPhieuTiepNhan)
  SELECT @MaHoaDon,0,N'ChoThanhToan',MaKH,@MaNV,MaPhieuTiepNhan FROM dbo.PhieuTiepNhan WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan;
  DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT MaThuoc,SoLuongYeuCau FROM dbo.ChiTietPhieuTiepNhan WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan ORDER BY MaThuoc;
  OPEN cur; FETCH NEXT FROM cur INTO @MaThuoc,@SoLuongCan;
  WHILE @@FETCH_STATUS=0
  BEGIN
   SET @ConCan=@SoLuongCan; SELECT @DonGia=DonGiaBan FROM dbo.Thuoc WHERE MaThuoc=@MaThuoc;
   WHILE @ConCan>0
   BEGIN
    SET @MaLo=NULL; SET @Ton=0;
    SELECT TOP(1) @MaLo=l.MaLo,@Ton=l.SoLuongTon-ISNULL(x.DaPhanBo,0)
    FROM dbo.LoThuoc l WITH(UPDLOCK,HOLDLOCK)
    OUTER APPLY (SELECT SUM(c.SoLuong) DaPhanBo FROM dbo.ChiTietHoaDon c WHERE c.MaHoaDon=@MaHoaDon AND c.MaLo=l.MaLo) x
    WHERE l.MaThuoc=@MaThuoc AND l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS DATE) AND l.SoLuongTon>ISNULL(x.DaPhanBo,0)
    ORDER BY l.HanSuDung,l.MaLo;
    IF @MaLo IS NULL THROW 51504,N'Tồn kho không đủ hoặc không còn lô hợp lệ để bán.',1;
    SET @Lay=CASE WHEN @Ton>=@ConCan THEN @ConCan ELSE @Ton END;
    SET @MaCTHD=CONCAT('CT',RIGHT(REPLACE(CONVERT(VARCHAR(36),NEWID()),'-',''),18));
    INSERT dbo.ChiTietHoaDon VALUES(@MaCTHD,@Lay,@DonGia,@Lay*@DonGia,@MaHoaDon,@MaThuoc,@MaLo);
    SET @Tong+=@Lay*@DonGia; SET @ConCan-=@Lay;
   END;
   FETCH NEXT FROM cur INTO @MaThuoc,@SoLuongCan;
  END;
  CLOSE cur; DEALLOCATE cur;
  UPDATE dbo.HoaDon SET TongTien=@Tong WHERE MaHoaDon=@MaHoaDon;
  UPDATE dbo.PhieuTiepNhan SET TrangThai=N'DaLapHoaDon' WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan;
  COMMIT; SELECT @MaHoaDon MaHoaDon,@Tong TongTien,N'Lập hóa đơn thành công, chờ thanh toán.' ThongBao;
 END TRY BEGIN CATCH
  IF CURSOR_STATUS('local','cur')>=0 CLOSE cur;
  IF CURSOR_STATUS('local','cur')>-3 DEALLOCATE cur;
  IF @@TRANCOUNT>0 ROLLBACK; THROW;
 END CATCH
END;
GO

/* SP 7: Xac nhan thanh toan, chi tru ton khi thanh toan thanh cong */
CREATE OR ALTER PROCEDURE dbo.sp_XacNhanThanhToan
 @MaHoaDon VARCHAR(20), @MaThanhToan VARCHAR(20), @PhuongThuc NVARCHAR(30), @SoTien DECIMAL(18,2), @ThanhCong BIT=1
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @TongTien DECIMAL(18,2),@TrangThai NVARCHAR(30);
  SELECT @TongTien=TongTien,@TrangThai=TrangThai FROM dbo.HoaDon WITH(UPDLOCK,HOLDLOCK) WHERE MaHoaDon=@MaHoaDon;
  IF @TongTien IS NULL THROW 51601,N'Không tìm thấy hóa đơn.',1;
  IF @TrangThai<>N'ChoThanhToan' THROW 51602,N'Hóa đơn không ở trạng thái chờ thanh toán.',1;
  IF @PhuongThuc NOT IN(N'TienMat',N'ChuyenKhoan') THROW 51603,N'Phương thức thanh toán không hợp lệ.',1;
  IF @SoTien<>@TongTien THROW 51604,N'Số tiền thanh toán phải đúng bằng tổng tiền hóa đơn.',1;
  IF @ThanhCong IS NULL THROW 51606,N'Phải xác nhận kết quả giao dịch.',1;
  IF @ThanhCong=0
  BEGIN
   INSERT dbo.ThanhToan(MaThanhToan,PhuongThuc,SoTien,TrangThai,MaHoaDon) VALUES(@MaThanhToan,@PhuongThuc,@SoTien,N'ThatBai',@MaHoaDon);
   COMMIT; SELECT N'Thanh toán thất bại; tồn kho không thay đổi.' ThongBao; RETURN;
  END;
  IF NOT EXISTS(SELECT 1 FROM dbo.ChiTietHoaDon WHERE MaHoaDon=@MaHoaDon) THROW 51607,N'Hóa đơn không có chi tiết.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietHoaDon c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaHoaDon=@MaHoaDon AND t.TrangThai<>N'DangKinhDoanh') THROW 51608,N'Có thuốc đã ngừng kinh doanh.',1;
  IF EXISTS(SELECT 1 FROM(SELECT MaLo,SUM(SoLuong) SL FROM dbo.ChiTietHoaDon WHERE MaHoaDon=@MaHoaDon GROUP BY MaLo)x
   JOIN dbo.LoThuoc l WITH(UPDLOCK,HOLDLOCK) ON l.MaLo=x.MaLo
   WHERE l.SoLuongTon<x.SL OR l.TrangThai<>N'DangBan' OR l.HanSuDung<=CAST(GETDATE() AS DATE))
   THROW 51605,N'Lô thuốc không đủ tồn kho hoặc không còn điều kiện bán.',1;
  INSERT dbo.ThanhToan(MaThanhToan,PhuongThuc,SoTien,TrangThai,MaHoaDon)
  VALUES(@MaThanhToan,@PhuongThuc,@SoTien,N'ThanhCong',@MaHoaDon);
  UPDATE l SET SoLuongTon=SoLuongTon-x.SL FROM dbo.LoThuoc l
  JOIN(SELECT MaLo,SUM(SoLuong) SL FROM dbo.ChiTietHoaDon WHERE MaHoaDon=@MaHoaDon GROUP BY MaLo)x ON x.MaLo=l.MaLo;
  UPDATE dbo.HoaDon SET TrangThai=N'DaThanhToan' WHERE MaHoaDon=@MaHoaDon;
  UPDATE p SET TrangThai=N'DaHoanThanh' FROM dbo.PhieuTiepNhan p JOIN dbo.HoaDon h ON h.MaPhieuTiepNhan=p.MaPhieuTiepNhan WHERE h.MaHoaDon=@MaHoaDon AND p.LaDonTrucTuyen=0;
  COMMIT; SELECT N'Thanh toán thành công; hóa đơn đã xác nhận và tồn kho đã giảm.' ThongBao;
 END TRY BEGIN CATCH IF @@TRANCOUNT>0 ROLLBACK; THROW; END CATCH
END;
GO

/* BoSungThuoc_Demo.sql */
-- CHI DUNG TREN DATABASE DEMO DO AN. Gia va ton kho gia lap, khong dung de ban thuoc that.
USE QuanLyNhaThuoc;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM dbo.Thuoc WHERE TenThuoc=N'Oresol 245 DHG')
BEGIN
 IF EXISTS (SELECT 1 FROM dbo.Thuoc WHERE MaThuoc='THUOC101') THROW 50001, N'Mã thuốc demo bị trùng; đổi mã trước khi chạy.', 1;
 INSERT dbo.Thuoc(MaThuoc,TenThuoc,HamLuong,DangBaoChe,DonViTinh,DonGiaBan,NhaSanXuat,LaThuocKeDon)
 VALUES('THUOC101',N'Oresol 245 DHG',N'4,1g/gói',N'Bột pha uống',N'Gói',3500,N'DHG Pharma',0);
 INSERT dbo.LoThuoc(MaLo,SoLo,HanSuDung,SoLuongTon,TrangThai,MaThuoc,ViTriLuuTru)
 VALUES('LODEMO101','DEMO-101','2028-12-31',60,N'DangBan','THUOC101',N'Kệ demo');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.Thuoc WHERE TenThuoc=N'Smecta 3g')
BEGIN
 IF EXISTS (SELECT 1 FROM dbo.Thuoc WHERE MaThuoc='THUOC102') THROW 50001, N'Mã thuốc demo bị trùng; đổi mã trước khi chạy.', 1;
 INSERT dbo.Thuoc(MaThuoc,TenThuoc,HamLuong,DangBaoChe,DonViTinh,DonGiaBan,NhaSanXuat,LaThuocKeDon)
 VALUES('THUOC102',N'Smecta 3g',N'3g',N'Bột pha hỗn dịch uống',N'Gói',6000,N'Ipsen',0);
 INSERT dbo.LoThuoc(MaLo,SoLo,HanSuDung,SoLuongTon,TrangThai,MaThuoc,ViTriLuuTru)
 VALUES('LODEMO102','DEMO-102','2028-12-31',60,N'DangBan','THUOC102',N'Kệ demo');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.Thuoc WHERE TenThuoc=N'Clanoz 10mg')
BEGIN
 IF EXISTS (SELECT 1 FROM dbo.Thuoc WHERE MaThuoc='THUOC103') THROW 50001, N'Mã thuốc demo bị trùng; đổi mã trước khi chạy.', 1;
 INSERT dbo.Thuoc(MaThuoc,TenThuoc,HamLuong,DangBaoChe,DonViTinh,DonGiaBan,NhaSanXuat,LaThuocKeDon)
 VALUES('THUOC103',N'Clanoz 10mg',N'10mg',N'Viên nén',N'Viên',2500,N'DHG Pharma',1);
 INSERT dbo.LoThuoc(MaLo,SoLo,HanSuDung,SoLuongTon,TrangThai,MaThuoc,ViTriLuuTru)
 VALUES('LODEMO103','DEMO-103','2028-12-31',60,N'DangBan','THUOC103',N'Kệ demo');
END;
COMMIT;
SELECT MaThuoc,TenThuoc,DonGiaBan FROM dbo.Thuoc ORDER BY MaThuoc;
GO

/* BoSungThuoc_V6.sql */
-- DỮ LIỆU GIẢ LẬP CHO ĐỒ ÁN, KHÔNG DÙNG CHO NHÀ THUỐC THỰC TẾ.
-- Cờ kê đơn = 1 áp dụng thận trọng cho mặt hàng chưa xác minh phân loại chính thức.
-- Không cập nhật hoặc xóa bản ghi hiện có; chạy lại không nhân đôi.
USE QuanLyNhaThuoc;
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Demo TABLE (Ma VARCHAR(20) PRIMARY KEY, Ten NVARCHAR(200), Ham NVARCHAR(100), Dang NVARCHAR(100), DVT NVARCHAR(50), Gia DECIMAL(18,2), Rx BIT, Ton INT, DaysToExpiry INT);
INSERT @Demo VALUES
('THUOC104',N'Ibuprofen 200mg',N'200mg',N'Viên nén',N'Viên',2000,1,100,540),
('THUOC105',N'Naproxen 250mg',N'250mg',N'Viên nén',N'Viên',3500,1,60,540),
('THUOC106',N'Diclofenac 50mg',N'50mg',N'Viên nén',N'Viên',3000,1,70,540),
('THUOC107',N'Paracetamol 250mg',N'250mg',N'Bột uống',N'Gói',2500,0,80,540),
('THUOC108',N'Paracetamol 650mg',N'650mg',N'Viên nén',N'Viên',2500,1,90,540),
('THUOC109',N'Cefalexin 500mg',N'500mg',N'Viên nang',N'Viên',4500,1,0,540),
('THUOC110',N'Cefuroxim 250mg',N'250mg',N'Viên nén',N'Viên',8000,1,4,540),
('THUOC111',N'Azithromycin 250mg',N'250mg',N'Viên nén',N'Viên',9000,1,70,25),
('THUOC112',N'Doxycyclin 100mg',N'100mg',N'Viên nang',N'Viên',4000,1,80,540),
('THUOC113',N'Pantoprazol 40mg',N'40mg',N'Viên nén',N'Viên',6500,1,90,540),
('THUOC114',N'Esomeprazol 20mg',N'20mg',N'Viên nang',N'Viên',7000,1,100,540),
('THUOC115',N'Lactulose 10g/15ml',N'10g/15ml',N'Dung dịch uống',N'Gói',8000,1,60,540),
('THUOC116',N'Simethicone 80mg',N'80mg',N'Viên nhai',N'Viên',3000,1,70,540),
('THUOC117',N'Racecadotril 100mg',N'100mg',N'Viên nang',N'Viên',6500,1,80,540),
('THUOC118',N'Acetylcystein 200mg',N'200mg',N'Bột uống',N'Gói',3500,1,90,540),
('THUOC119',N'Bromhexin 8mg',N'8mg',N'Viên nén',N'Viên',2000,1,100,540),
('THUOC120',N'Ambroxol 30mg',N'30mg',N'Viên nén',N'Viên',2500,1,60,540),
('THUOC121',N'Dextromethorphan 15mg',N'15mg',N'Viên nén',N'Viên',2000,1,0,540),
('THUOC122',N'Guaifenesin 100mg',N'100mg',N'Viên nén',N'Viên',2500,1,4,540),
('THUOC123',N'Fexofenadin 120mg',N'120mg',N'Viên nén',N'Viên',6000,1,90,25),
('THUOC124',N'Desloratadin 5mg',N'5mg',N'Viên nén',N'Viên',5000,1,100,540),
('THUOC125',N'Clorpheniramin 4mg',N'4mg',N'Viên nén',N'Viên',1000,1,60,540),
('THUOC126',N'Vitamin B1 100mg',N'100mg',N'Viên nén',N'Viên',1500,1,70,540),
('THUOC127',N'Vitamin B6 50mg',N'50mg',N'Viên nén',N'Viên',1800,1,80,540),
('THUOC128',N'Vitamin B12 500mcg',N'500mcg',N'Viên nén',N'Viên',3000,1,90,540),
('THUOC129',N'Vitamin D3 400IU',N'400IU',N'Viên nang',N'Viên',2500,1,100,540),
('THUOC130',N'Calci carbonat 500mg',N'500mg',N'Viên nén',N'Viên',3000,1,60,540),
('THUOC131',N'Povidon iod 10%',N'10%',N'Dung dịch dùng ngoài',N'Chai',25000,1,70,540),
('THUOC132',N'Natri clorid 0,9% 10ml',N'0,9%',N'Dung dịch',N'Ống',3000,0,80,540),
('THUOC133',N'Kẽm oxyd 10%',N'10%',N'Kem dùng ngoài',N'Tuýp',22000,1,90,540),
('THUOC134',N'Clotrimazol 1%',N'1%',N'Kem dùng ngoài',N'Tuýp',30000,1,100,540);
BEGIN TRY
 BEGIN TRANSACTION;
 IF EXISTS (SELECT 1 FROM @Demo d JOIN dbo.Thuoc t ON t.MaThuoc=d.Ma WHERE t.TenThuoc<>d.Ten)
  THROW 50001,N'Mã thuốc đã được dùng cho sản phẩm khác. Không có dữ liệu nào được thêm.',1;
 DECLARE @Added TABLE (Ma VARCHAR(20) PRIMARY KEY);
 INSERT dbo.Thuoc(MaThuoc,TenThuoc,HamLuong,DangBaoChe,DonViTinh,DonGiaBan,NhaSanXuat,LaThuocKeDon)
 OUTPUT inserted.MaThuoc INTO @Added
 SELECT d.Ma,d.Ten,d.Ham,d.Dang,d.DVT,d.Gia,NULL,d.Rx FROM @Demo d
 WHERE NOT EXISTS(SELECT 1 FROM dbo.Thuoc t WITH (UPDLOCK,HOLDLOCK) WHERE t.MaThuoc=d.Ma OR t.TenThuoc=d.Ten);
 INSERT dbo.LoThuoc(MaLo,SoLo,HanSuDung,SoLuongTon,TrangThai,MaThuoc,ViTriLuuTru)
 SELECT 'LODEMO'+RIGHT(d.Ma,3),'DEMO-'+RIGHT(d.Ma,3),DATEADD(day,d.DaysToExpiry,CAST(GETDATE() AS date)),d.Ton,N'DangBan',d.Ma,N'Kệ demo' FROM @Demo d JOIN @Added a ON a.Ma=d.Ma;
 COMMIT;
 SELECT COUNT(*) AS SoThuocMoi FROM @Added;
 SELECT COUNT(*) AS TongSanPham FROM dbo.Thuoc WHERE TrangThai=N'DangKinhDoanh';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK;
 THROW;
END CATCH;
GO

/* KiemTra_Database_V4.sql */
-- Chi doc du lieu; khong sua hay xoa. Chay sau CapNhat_NghiepVu_V4.sql.
USE QuanLyNhaThuoc;
SELECT OBJECT_NAME(object_id) ThuTuc,name ThamSo FROM sys.parameters WHERE object_id IN(OBJECT_ID(N'dbo.sp_LapHoaDon'),OBJECT_ID(N'dbo.sp_XacNhanThanhToan')) ORDER BY ThuTuc,parameter_id;
SELECT t.MaThuoc,t.TenThuoc,t.DonViTinh,t.LaThuocKeDon,ISNULL(SUM(CASE WHEN l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS DATE) THEN l.SoLuongTon ELSE 0 END),0) TonKhaDung FROM dbo.Thuoc t LEFT JOIN dbo.LoThuoc l ON l.MaThuoc=t.MaThuoc GROUP BY t.MaThuoc,t.TenThuoc,t.DonViTinh,t.LaThuocKeDon ORDER BY t.MaThuoc;
-- Hoa don cho thanh toan dang co lo khong du ton (can nhan vien xem xet, khong tu sua).
SELECT h.MaHoaDon,x.MaLo,x.SoLuong,l.SoLuongTon,l.TrangThai,l.HanSuDung FROM dbo.HoaDon h JOIN (SELECT MaHoaDon,MaLo,SUM(SoLuong) SoLuong FROM dbo.ChiTietHoaDon GROUP BY MaHoaDon,MaLo)x ON x.MaHoaDon=h.MaHoaDon JOIN dbo.LoThuoc l ON l.MaLo=x.MaLo WHERE h.TrangThai=N'ChoThanhToan' AND (x.SoLuong>l.SoLuongTon OR l.TrangThai<>N'DangBan' OR l.HanSuDung<=CAST(GETDATE() AS DATE));
-- Hoa don lech tong: ky vong khong co dong.
SELECT h.MaHoaDon,h.TongTien,ISNULL(SUM(c.ThanhTien),0) TongChiTiet FROM dbo.HoaDon h LEFT JOIN dbo.ChiTietHoaDon c ON c.MaHoaDon=h.MaHoaDon GROUP BY h.MaHoaDon,h.TongTien HAVING h.TongTien<>ISNULL(SUM(c.ThanhTien),0);
-- Hoa don da thanh toan nhung thieu giao dich thanh cong: ky vong khong co dong.
SELECT h.MaHoaDon FROM dbo.HoaDon h WHERE h.TrangThai=N'DaThanhToan' AND NOT EXISTS(SELECT 1 FROM dbo.ThanhToan t WHERE t.MaHoaDon=h.MaHoaDon AND t.TrangThai=N'ThanhCong' AND t.SoTien=h.TongTien);
GO
