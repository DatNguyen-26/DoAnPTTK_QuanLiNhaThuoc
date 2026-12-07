using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class OnlineOrdersController : Controller
    {
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string status)
        {
            var allowed = new[] { "ChoXacNhan", "DaXacNhan", "DangXuLy", "DaHoanThanh", "DaHuy" };
            if (!Array.Exists(allowed, x => x == status)) status = null;
            ViewBag.Status = status ?? "";
            ViewBag.Title = "Đơn hàng trực tuyến";
            return View(_read.Query(
                "SELECT TOP(500) p.MaPhieuTiepNhan AS MaDonHang,p.NgayTiepNhan AS NgayDat,k.TenKH,p.TenNguoiNhan,p.SoDienThoaiNhan, " +
                "COALESCE(h.TongTien,(SELECT SUM(c.SoLuongYeuCau*c.DonGiaLucDat) FROM dbo.ChiTietPhieuTiepNhan c WHERE c.MaPhieuTiepNhan=p.MaPhieuTiepNhan),0) AS TongTien, " +
                "p.TrangThai,p.PhuongThucThanhToan,h.MaHoaDon,CASE WHEN h.TrangThai=N'DaThanhToan' THEN N'DaThanhToan' WHEN h.TrangThai=N'ChoThanhToan' THEN N'ChoThanhToan' ELSE N'ChuaLapHoaDon' END AS TrangThaiHoaDon " +
                "FROM dbo.PhieuTiepNhan p JOIN dbo.KhachHang k ON k.MaKH=p.MaKH LEFT JOIN dbo.HoaDon h ON h.MaPhieuTiepNhan=p.MaPhieuTiepNhan " +
                "WHERE p.LaDonTrucTuyen=1 AND (@status IS NULL OR p.TrangThai=@status) " +
                "ORDER BY CASE WHEN p.TrangThai=N'ChoXacNhan' THEN 0 ELSE 1 END,p.NgayTiepNhan DESC",
                new SqlParameter("@status", SqlDbType.NVarChar, 30) { Value = (object)status ?? DBNull.Value }));
        }

        public ActionResult Details(string id)
        {
            var rows = _read.Query(
                "SELECT p.MaPhieuTiepNhan AS MaDonHang,p.NgayTiepNhan AS NgayDat,p.TrangThai,p.TenNguoiNhan,p.SoDienThoaiNhan,p.DiaChiNhan,p.GhiChu,p.PhuongThucThanhToan,k.TenKH,k.MaKH,k.SoDienThoai AS SoDienThoaiTaiKhoan, " +
                "COALESCE(h.TongTien,(SELECT SUM(c.SoLuongYeuCau*c.DonGiaLucDat) FROM dbo.ChiTietPhieuTiepNhan c WHERE c.MaPhieuTiepNhan=p.MaPhieuTiepNhan),0) AS TongTien,h.MaHoaDon, " +
                "CASE WHEN h.TrangThai=N'DaThanhToan' THEN N'DaThanhToan' WHEN h.TrangThai=N'ChoThanhToan' THEN N'ChoThanhToan' ELSE N'ChuaLapHoaDon' END AS TrangThaiHoaDon " +
                "FROM dbo.PhieuTiepNhan p JOIN dbo.KhachHang k ON k.MaKH=p.MaKH LEFT JOIN dbo.HoaDon h ON h.MaPhieuTiepNhan=p.MaPhieuTiepNhan " +
                "WHERE p.MaPhieuTiepNhan=@id AND p.LaDonTrucTuyen=1",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (rows.Rows.Count == 0) return HttpNotFound();
            ViewBag.Lines = _read.Query(
                "SELECT c.MaThuoc,t.TenThuoc AS TenThuocLucDat,c.SoLuongYeuCau AS SoLuong,c.DonGiaLucDat AS DonGia,c.SoLuongYeuCau*c.DonGiaLucDat AS ThanhTien " +
                "FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaPhieuTiepNhan=@id ORDER BY t.TenThuoc",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.History = _read.Query(
                "SELECT p.TrangThai,p.NgayTiepNhan AS ThoiGian,p.GhiChu,n.HoTen FROM dbo.PhieuTiepNhan p LEFT JOIN dbo.NhanVien n ON n.MaNV=p.MaNV WHERE p.MaPhieuTiepNhan=@id",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.Title = "Chi tiết đơn " + id;
            return View(rows.Rows[0]);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Confirm(string id)
        {
            var user = CurrentUser.Get(HttpContext);
            if (user == null) return new HttpUnauthorizedResult();
            try
            {
                var invoiceId = _write.InSerializableTransaction((connection, tx) =>
                {
                    using (var cmd = new SqlCommand("SELECT TrangThai FROM dbo.PhieuTiepNhan WITH(UPDLOCK,HOLDLOCK) WHERE MaPhieuTiepNhan=@id AND LaDonTrucTuyen=1", connection, tx))
                    {
                        cmd.Parameters.Add(new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
                        if (!string.Equals(Convert.ToString(cmd.ExecuteScalar()), "ChoXacNhan", StringComparison.Ordinal))
                            throw new InvalidOperationException("Không tìm thấy đơn hoặc đơn không còn ở trạng thái chờ xác nhận.");
                    }
                    var details = new DataTable();
                    using (var cmd = new SqlCommand("SELECT MaThuoc,SoLuongYeuCau FROM dbo.ChiTietPhieuTiepNhan WHERE MaPhieuTiepNhan=@id ORDER BY MaThuoc", connection, tx))
                    {
                        cmd.Parameters.Add(new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
                        using (var reader = cmd.ExecuteReader()) { details.Load(reader); }
                    }
                    if (details.Rows.Count == 0) throw new InvalidOperationException("Đơn hàng chưa có chi tiết sản phẩm.");
                    foreach (DataRow line in details.Rows)
                    {
                        using (var cmd = new SqlCommand(
                            "SELECT t.LaThuocKeDon,ISNULL((SELECT SUM(l.SoLuongTon) FROM dbo.LoThuoc l WITH(UPDLOCK,HOLDLOCK) WHERE l.MaThuoc=t.MaThuoc AND l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS date)),0) " +
                            "- ISNULL((SELECT SUM(c.SoLuong) FROM dbo.ChiTietHoaDon c JOIN dbo.HoaDon h ON h.MaHoaDon=c.MaHoaDon WHERE c.MaThuoc=t.MaThuoc AND h.TrangThai=N'ChoThanhToan'),0) " +
                            "- ISNULL((SELECT SUM(c.SoLuongYeuCau) FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.PhieuTiepNhan p WITH(UPDLOCK,HOLDLOCK) ON p.MaPhieuTiepNhan=c.MaPhieuTiepNhan WHERE c.MaThuoc=t.MaThuoc AND p.LaDonTrucTuyen=1 AND p.TrangThai=N'ChoXacNhan' AND p.MaPhieuTiepNhan<>@order),0) AS Ton " +
                            "FROM dbo.Thuoc t WITH(UPDLOCK,HOLDLOCK) WHERE t.MaThuoc=@product AND t.TrangThai=N'DangKinhDoanh'", connection, tx))
                        {
                            cmd.Parameters.Add(new SqlParameter("@order", SqlDbType.VarChar, 20) { Value = id });
                            cmd.Parameters.Add(new SqlParameter("@product", SqlDbType.VarChar, 20) { Value = line["MaThuoc"] });
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (!reader.Read() || reader.GetBoolean(0)) throw new InvalidOperationException("Đơn có thuốc không đủ điều kiện bán trực tuyến.");
                                var stock = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                                if (stock < Convert.ToInt32(line["SoLuongYeuCau"])) throw new InvalidOperationException("Tồn khả dụng đã thay đổi; một sản phẩm không còn đủ số lượng.");
                            }
                        }
                    }
                    SqlHelper.Exec(connection, tx,
                        "UPDATE dbo.PhieuTiepNhan SET TrangThai=N'DaXacNhan',MaNV=@staff WHERE MaPhieuTiepNhan=@id AND TrangThai=N'ChoXacNhan' AND LaDonTrucTuyen=1",
                        new SqlParameter("@staff", SqlDbType.VarChar, 20) { Value = user.MaNV }, new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
                    var output = new SqlParameter("@MaHoaDon", SqlDbType.VarChar, 20) { Direction = ParameterDirection.Output };
                    using (var cmd = new SqlCommand("dbo.sp_LapHoaDon", connection, tx) { CommandType = CommandType.StoredProcedure })
                    {
                        cmd.Parameters.Add(new SqlParameter("@MaPhieuTiepNhan", SqlDbType.VarChar, 20) { Value = id });
                        cmd.Parameters.Add(new SqlParameter("@MaNV", SqlDbType.VarChar, 20) { Value = user.MaNV });
                        cmd.Parameters.Add(output);
                        cmd.ExecuteNonQuery();
                    }
                    var invoice = Convert.ToString(output.Value);
                    if (string.IsNullOrWhiteSpace(invoice)) throw new InvalidOperationException("Không lập được hóa đơn cho đơn hàng.");
                    SqlHelper.Exec(connection, tx,
                        "UPDATE dbo.PhieuTiepNhan SET TrangThai=N'DaXacNhan',MaNV=@staff WHERE MaPhieuTiepNhan=@id",
                        new SqlParameter("@staff", SqlDbType.VarChar, 20) { Value = user.MaNV }, new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
                    return invoice;
                });
                TempData["Ok"] = "Đã xác nhận đơn và lập hóa đơn " + invoiceId + ". Chưa ghi nhận thanh toán.";
            }
            catch (Exception ex) { TempData["Err"] = "Không xác nhận được đơn hàng: " + ex.Message; }
            return RedirectToAction("Details", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Cancel(string id, string reason)
        {
            var user = CurrentUser.Get(HttpContext);
            if (user == null) return new HttpUnauthorizedResult();
            try
            {
                _write.InSerializableTransaction((connection, tx) =>
                {
                    var data = new DataTable();
                    using (var cmd = new SqlCommand("SELECT p.TrangThai,h.MaHoaDon FROM dbo.PhieuTiepNhan p WITH(UPDLOCK,HOLDLOCK) LEFT JOIN dbo.HoaDon h ON h.MaPhieuTiepNhan=p.MaPhieuTiepNhan WHERE p.MaPhieuTiepNhan=@id AND p.LaDonTrucTuyen=1", connection, tx))
                    {
                        cmd.Parameters.Add(new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
                        using (var reader = cmd.ExecuteReader()) data.Load(reader);
                    }
                    if (data.Rows.Count == 0) throw new InvalidOperationException("Không tìm thấy đơn hàng.");
                    var status = Convert.ToString(data.Rows[0]["TrangThai"]);
                    var invoice = data.Rows[0]["MaHoaDon"] == DBNull.Value ? null : Convert.ToString(data.Rows[0]["MaHoaDon"]);
                    if (status == "DaHuy" || status == "DaHoanThanh") throw new InvalidOperationException("Đơn hàng đã kết thúc.");
                    if (invoice != null)
                    {
                        SqlHelper.Exec(connection, tx,
                            "IF NOT EXISTS(SELECT 1 FROM dbo.HoaDon WITH(UPDLOCK,HOLDLOCK) WHERE MaHoaDon=@invoice AND TrangThai=N'ChoThanhToan') THROW 52001,N'Hóa đơn đã thanh toán hoặc không còn chờ thanh toán.',1; " +
                            "IF EXISTS(SELECT 1 FROM dbo.ThanhToan WHERE MaHoaDon=@invoice AND TrangThai=N'ThanhCong') THROW 52002,N'Không thể hủy đơn đã thanh toán.',1; UPDATE dbo.HoaDon SET TrangThai=N'Huy' WHERE MaHoaDon=@invoice",
                            new SqlParameter("@invoice", SqlDbType.VarChar, 20) { Value = invoice });
                    }
                    SqlHelper.Exec(connection, tx,
                        "UPDATE dbo.PhieuTiepNhan SET TrangThai=N'DaHuy',GhiChu=@reason WHERE MaPhieuTiepNhan=@id",
                        new SqlParameter("@reason", SqlDbType.NVarChar, 1000) { Value = string.IsNullOrWhiteSpace(reason) ? "Nhà thuốc đã hủy đơn." : reason.Trim() },
                        new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
                    return true;
                });
                TempData["Ok"] = "Đã hủy đơn hàng; tồn kho không bị trừ.";
            }
            catch (Exception ex) { TempData["Err"] = "Không hủy được đơn hàng: " + ex.Message; }
            return RedirectToAction("Details", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Advance(string id)
        {
            var user = CurrentUser.Get(HttpContext);
            if (user == null) return new HttpUnauthorizedResult();
            try
            {
                _write.InSerializableTransaction((connection, tx) =>
                {
                    var row = new DataTable();
                    using (var cmd = new SqlCommand("SELECT p.TrangThai,h.MaHoaDon FROM dbo.PhieuTiepNhan p WITH(UPDLOCK,HOLDLOCK) LEFT JOIN dbo.HoaDon h ON h.MaPhieuTiepNhan=p.MaPhieuTiepNhan WHERE p.MaPhieuTiepNhan=@id AND p.LaDonTrucTuyen=1", connection, tx))
                    {
                        cmd.Parameters.Add(new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
                        using (var reader = cmd.ExecuteReader()) row.Load(reader);
                    }
                    if (row.Rows.Count == 0) throw new InvalidOperationException("Không tìm thấy đơn hàng.");
                    var status = Convert.ToString(row.Rows[0]["TrangThai"]);
                    var invoice = row.Rows[0]["MaHoaDon"] == DBNull.Value ? null : Convert.ToString(row.Rows[0]["MaHoaDon"]);
                    string next;
                    if (status == "DaXacNhan") next = "DangXuLy";
                    else if (status == "DangXuLy")
                    {
                        if (string.IsNullOrEmpty(invoice) || Convert.ToInt32(SqlHelper.Scalar(connection, tx, "SELECT COUNT(*) FROM dbo.HoaDon WHERE MaHoaDon=@invoice AND TrangThai=N'DaThanhToan'", new SqlParameter("@invoice", SqlDbType.VarChar, 20) { Value = (object)invoice ?? DBNull.Value })) == 0)
                            throw new InvalidOperationException("Chỉ hoàn thành đơn sau khi hóa đơn đã được thanh toán.");
                        next = "DaHoanThanh";
                    }
                    else throw new InvalidOperationException("Đơn hàng không ở trạng thái có thể chuyển tiếp.");
                    SqlHelper.Exec(connection, tx, "UPDATE dbo.PhieuTiepNhan SET TrangThai=@next WHERE MaPhieuTiepNhan=@id",
                        new SqlParameter("@next", SqlDbType.NVarChar, 30) { Value = next }, new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
                    return true;
                });
                TempData["Ok"] = "Đã cập nhật trạng thái đơn hàng.";
            }
            catch (Exception ex) { TempData["Err"] = "Không cập nhật được đơn hàng: " + ex.Message; }
            return RedirectToAction("Details", new { id });
        }
    }
}
