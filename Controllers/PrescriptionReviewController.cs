using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class PrescriptionReviewController : Controller
    {
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string status)
        {
            var allowed = new[] { "ChoXacMinh", "CanBoSung", "DaXacMinh", "TuChoi" };
            if (!Array.Exists(allowed, x => x == status)) status = null;
            ViewBag.Status = status ?? ""; ViewBag.Title = "Duyệt đơn thuốc trực tuyến";
            return View(_read.Query(
                "SELECT TOP(300) d.MaDonThuoc AS MaYeuCau,p.NgayTiepNhan AS NgayGui,d.SoDonThuoc,d.BacSiKeDon,d.TrangThai,c.SoLuong,k.TenKH,t.TenThuoc " +
                "FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan JOIN dbo.ChiTietDonThuoc c ON c.MaDonThuoc=d.MaDonThuoc JOIN dbo.KhachHang k ON k.MaKH=p.MaKH JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc " +
                "WHERE p.MaNV IS NULL AND (@status IS NULL OR d.TrangThai=@status) ORDER BY CASE WHEN d.TrangThai IN(N'ChoXacMinh',N'CanBoSung') THEN 0 ELSE 1 END,p.NgayTiepNhan",
                new SqlParameter("@status", SqlDbType.NVarChar, 30) { Value = (object)status ?? DBNull.Value }));
        }

        public ActionResult Details(string id)
        {
            var request = _read.Query(
                "SELECT d.MaDonThuoc AS MaYeuCau,p.MaKH,c.MaThuoc,c.SoLuong,d.SoDonThuoc,d.NgayKeDon,d.BacSiKeDon,d.CoSoKham,d.GhiChu AS NoiDungBoSung,d.TenTep,d.LoaiTep,d.TrangThai,d.LyDoXuLy,p.NgayTiepNhan AS NgayGui,d.NgayXuLy,k.TenKH,k.SoDienThoai,t.TenThuoc,t.HamLuong,n.HoTen AS NhanVienXuLy " +
                "FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan JOIN dbo.ChiTietDonThuoc c ON c.MaDonThuoc=d.MaDonThuoc JOIN dbo.KhachHang k ON k.MaKH=p.MaKH JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc LEFT JOIN dbo.NhanVien n ON n.MaNV=d.MaNVXuLy " +
                "WHERE p.MaNV IS NULL AND d.MaDonThuoc=@id",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (request.Rows.Count == 0) return HttpNotFound();
            ViewBag.History = _read.Query(
                "SELECT d.TrangThai,COALESCE(d.NgayXuLy,p.NgayTiepNhan) AS ThoiGian,COALESCE(d.LyDoXuLy,d.GhiChu) AS GhiChu,n.HoTen " +
                "FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan LEFT JOIN dbo.NhanVien n ON n.MaNV=d.MaNVXuLy WHERE d.MaDonThuoc=@id",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.Title = "Kiểm tra đơn thuốc";
            return View(request.Rows[0]);
        }

        public ActionResult Download(string id)
        {
            var rows = _read.Query("SELECT TepDonThuoc,LoaiTep,TenTep FROM dbo.DonThuoc WHERE MaDonThuoc=@id",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (rows.Rows.Count == 0 || rows.Rows[0]["TepDonThuoc"] == DBNull.Value) return HttpNotFound();
            var row = rows.Rows[0];
            return File((byte[])row["TepDonThuoc"], Convert.ToString(row["LoaiTep"]), Convert.ToString(row["TenTep"]));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Review(string id, string decision, string reason)
        {
            var user = CurrentUser.Get(HttpContext);
            if (user == null || (user.Role != AppRole.QuanLy && user.Role != AppRole.DuocSi)) return new HttpUnauthorizedResult();
            if (decision != "DaXacMinh" && decision != "CanBoSung" && decision != "TuChoi")
            { TempData["Err"] = "Trạng thái xử lý không hợp lệ."; return RedirectToAction("Details", new { id }); }
            if (decision != "DaXacMinh" && string.IsNullOrWhiteSpace(reason))
            { TempData["Err"] = "Hãy ghi rõ nội dung cần bổ sung hoặc lý do từ chối."; return RedirectToAction("Details", new { id }); }
            if (reason != null && reason.Length > 500) reason = reason.Substring(0, 500);
            try
            {
                _write.InSerializableTransaction((connection, tx) =>
                {
                    var status = Convert.ToString(SqlHelper.Scalar(connection, tx,
                        "SELECT d.TrangThai FROM dbo.DonThuoc d WITH(UPDLOCK,HOLDLOCK) JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan WHERE d.MaDonThuoc=@id AND p.MaNV IS NULL",
                        new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" }));
                    if (status != "ChoXacMinh" && status != "CanBoSung") throw new InvalidOperationException("Yêu cầu này đã được xử lý hoặc không còn chờ dược sĩ.");
                    SqlHelper.Exec(connection, tx,
                        "UPDATE dbo.DonThuoc SET TrangThai=@status,LyDoXuLy=@reason,MaNVXuLy=@staff,NgayXuLy=SYSDATETIME() WHERE MaDonThuoc=@id",
                        new SqlParameter("@status", SqlDbType.NVarChar, 30) { Value = decision },
                        new SqlParameter("@reason", SqlDbType.NVarChar, 500) { Value = (object)(reason ?? "Đã kiểm tra tài liệu.") },
                        new SqlParameter("@staff", SqlDbType.VarChar, 20) { Value = user.MaNV }, new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
                    return true;
                });
                TempData["Ok"] = decision == "DaXacMinh" ? "Đã xác minh tài liệu đơn thuốc. Việc bán thuốc vẫn cần được xử lý bởi nhà thuốc." : decision == "CanBoSung" ? "Đã yêu cầu khách bổ sung thông tin." : "Đã từ chối yêu cầu.";
            }
            catch (InvalidOperationException ex) { TempData["Err"] = ex.Message; }
            catch (SqlException) { TempData["Err"] = "Không lưu được kết quả kiểm tra."; }
            return RedirectToAction("Details", new { id });
        }
    }
}
