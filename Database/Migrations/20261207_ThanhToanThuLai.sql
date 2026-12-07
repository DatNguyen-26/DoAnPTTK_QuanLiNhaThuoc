/*
  Migration an toan: cho phep ghi nhan nhieu lan thanh toan that bai cho mot hoa don,
  nhung van chi chap nhan toi da mot giao dich thanh cong. Khong xoa du lieu giao dich.
  Sao luu database truoc khi ap dung. Chay mot lan tren database QuanLyNhaThuoc.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @constraint sysname, @sql nvarchar(max);

SELECT TOP (1) @constraint = kc.name
FROM sys.key_constraints kc
JOIN sys.index_columns ic ON ic.object_id = kc.parent_object_id AND ic.index_id = kc.unique_index_id AND ic.key_ordinal = 1
JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE kc.parent_object_id = OBJECT_ID(N'dbo.ThanhToan') AND kc.type = N'UQ' AND c.name = N'MaHoaDon'
  AND (SELECT COUNT(*) FROM sys.index_columns x WHERE x.object_id=ic.object_id AND x.index_id=ic.index_id AND x.key_ordinal>0)=1;
IF @constraint IS NOT NULL
BEGIN
  SET @sql = N'ALTER TABLE dbo.ThanhToan DROP CONSTRAINT ' + QUOTENAME(@constraint) + N';';
  EXEC sys.sp_executesql @sql;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ThanhToan') AND name=N'UX_ThanhToan_MaHoaDon_ThanhCong')
  CREATE UNIQUE INDEX UX_ThanhToan_MaHoaDon_ThanhCong ON dbo.ThanhToan(MaHoaDon) WHERE TrangThai=N'ThanhCong';
COMMIT TRANSACTION;
GO

CREATE OR ALTER PROCEDURE dbo.sp_XacNhanThanhToan
 @MaHoaDon VARCHAR(20), @MaThanhToan VARCHAR(20), @PhuongThuc NVARCHAR(30),
 @SoTien DECIMAL(18,2), @ThanhCong BIT=1
AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 BEGIN TRY
  BEGIN TRAN;
  DECLARE @TongTien DECIMAL(18,2), @TrangThai NVARCHAR(30);
  SELECT @TongTien=TongTien,@TrangThai=TrangThai
  FROM dbo.HoaDon WITH(UPDLOCK,HOLDLOCK) WHERE MaHoaDon=@MaHoaDon;
  IF @TongTien IS NULL THROW 51601,N'Khong tim thay hoa don.',1;
  IF @TrangThai<>N'ChoThanhToan' THROW 51602,N'Hoa don khong o trang thai cho thanh toan.',1;
  IF @PhuongThuc NOT IN(N'TienMat',N'ChuyenKhoan') THROW 51603,N'Phuong thuc thanh toan khong hop le.',1;
  IF @SoTien<>@TongTien THROW 51604,N'So tien thanh toan phai bang tong tien hoa don.',1;

  IF @ThanhCong=0
  BEGIN
   INSERT dbo.ThanhToan(MaThanhToan,PhuongThuc,SoTien,TrangThai,MaHoaDon)
   VALUES(@MaThanhToan,@PhuongThuc,@SoTien,N'ThatBai',@MaHoaDon);
   COMMIT; SELECT N'Thanh toan that bai da duoc ghi nhan; ton kho khong thay doi.' ThongBao; RETURN;
  END;

  IF EXISTS(SELECT 1 FROM dbo.ChiTietHoaDon c JOIN dbo.Thuoc t WITH(UPDLOCK,HOLDLOCK) ON t.MaThuoc=c.MaThuoc
   WHERE c.MaHoaDon=@MaHoaDon AND t.TrangThai<>N'DangKinhDoanh')
   THROW 51606,N'Thuoc da ngung kinh doanh, khong the xac nhan thanh toan.',1;

  IF EXISTS(SELECT 1 FROM(SELECT MaLo,SUM(SoLuong) SL FROM dbo.ChiTietHoaDon WHERE MaHoaDon=@MaHoaDon GROUP BY MaLo)x
   JOIN dbo.LoThuoc l WITH(UPDLOCK,HOLDLOCK) ON l.MaLo=x.MaLo
   WHERE l.SoLuongTon<x.SL OR l.TrangThai<>N'DangBan' OR l.HanSuDung<=CAST(GETDATE() AS DATE))
   THROW 51605,N'Lo thuoc khong du ton kho hoac khong con dieu kien ban.',1;

  INSERT dbo.ThanhToan(MaThanhToan,PhuongThuc,SoTien,TrangThai,MaHoaDon)
  VALUES(@MaThanhToan,@PhuongThuc,@SoTien,N'ThanhCong',@MaHoaDon);
  UPDATE l SET SoLuongTon=SoLuongTon-x.SL FROM dbo.LoThuoc l
  JOIN(SELECT MaLo,SUM(SoLuong) SL FROM dbo.ChiTietHoaDon WHERE MaHoaDon=@MaHoaDon GROUP BY MaLo)x ON x.MaLo=l.MaLo;
  UPDATE dbo.HoaDon SET TrangThai=N'DaThanhToan' WHERE MaHoaDon=@MaHoaDon;
  COMMIT; SELECT N'Thanh toan thanh cong; hoa don da xac nhan va ton kho da giam.' ThongBao;
 END TRY
 BEGIN CATCH
  IF @@TRANCOUNT>0 ROLLBACK;
  THROW;
 END CATCH
END;
GO

/* Lap hoa don tu phieu tiep nhan: khoa va kiem tra lai trang thai thuoc, don thuoc,
   ton kho va han dung trong transaction; phan bo lo theo FEFO. */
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
   THROW 51501,N'Phieu tiep nhan chua xac nhan hoac khong ton tai.',1;
  IF EXISTS(SELECT 1 FROM dbo.HoaDon WHERE MaPhieuTiepNhan=@MaPhieuTiepNhan)
   THROW 51502,N'Phieu tiep nhan da duoc lap hoa don.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t WITH(UPDLOCK,HOLDLOCK) ON t.MaThuoc=c.MaThuoc
   WHERE c.MaPhieuTiepNhan=@MaPhieuTiepNhan AND t.TrangThai<>N'DangKinhDoanh')
   THROW 51505,N'Thuoc da ngung kinh doanh, khong the lap hoa don.',1;
  IF EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc
   WHERE c.MaPhieuTiepNhan=@MaPhieuTiepNhan AND t.LaThuocKeDon=1 AND NOT EXISTS(
    SELECT 1 FROM dbo.DonThuoc d JOIN dbo.ChiTietDonThuoc dd ON dd.MaDonThuoc=d.MaDonThuoc
    WHERE d.MaPhieuTiepNhan=@MaPhieuTiepNhan AND dd.MaThuoc=c.MaThuoc AND dd.SoLuong>=c.SoLuongYeuCau))
   THROW 51503,N'Thieu don thuoc hop le hoac so luong ke khong du.',1;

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
    IF @MaLo IS NULL THROW 51504,N'Ton kho khong du hoac khong con lo hop le de ban.',1;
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
  COMMIT; SELECT @MaHoaDon MaHoaDon,@Tong TongTien,N'Lap hoa don thanh cong, cho thanh toan.' ThongBao;
 END TRY BEGIN CATCH
  IF CURSOR_STATUS('local','cur')>=0 CLOSE cur;
  IF CURSOR_STATUS('local','cur')>-3 DEALLOCATE cur;
  IF @@TRANCOUNT>0 ROLLBACK; THROW;
 END CATCH
END;
GO
