using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Security;
using static DoAnPTTK_QuanLiNhaThuoc.DataAccess.SqlHelper;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>Điều chỉnh tồn kho theo phiếu kiểm kê đã duyệt (gọi sp_DieuChinhTonKho). Quyền: QuanLy + Kho.</summary>
    public class DieuChinhController : Controller
    {
        private readonly SqlWriteRepository _db = new SqlWriteRepository();

        public ActionResult Index()
        {
            DataTable cho, lichSu;
            try
            {
                cho = _db.Query(
                    "SELECT k.MaPhieuKiemKe, k.NgayKiemKe, k.NgayDuyet, v.HoTen AS NguoiLap, " +
                    "(SELECT COUNT(*) FROM dbo.ChiTietKiemKe c WHERE c.MaPhieuKiemKe = k.MaPhieuKiemKe AND c.ChenhLech <> 0) AS SoLoLech " +
                    "FROM dbo.PhieuKiemKe k JOIN dbo.NhanVien v ON v.MaNV = k.MaNV " +
                    "WHERE k.TrangThai = N'DaDuyet' AND k.DaDieuChinh = 0 ORDER BY k.NgayDuyet DESC, k.MaPhieuKiemKe DESC");
                lichSu = _db.Query(
                    "SELECT TOP (100) h.MaLichSu, h.NgayDieuChinh, h.MaPhieuKiemKe, l.SoLo, t.TenThuoc, " +
                    "h.SoLuongTruoc, h.SoLuongSau, h.ChenhLech, h.LyDo, v.HoTen " +
                    "FROM dbo.LichSuDieuChinhTonKho h JOIN dbo.LoThuoc l ON l.MaLo = h.MaLo " +
                    "JOIN dbo.Thuoc t ON t.MaThuoc = l.MaThuoc JOIN dbo.NhanVien v ON v.MaNV = h.MaNV " +
                    "ORDER BY h.NgayDieuChinh DESC, h.MaLichSu DESC");
            }
            catch (SqlException)
            {
                cho = new DataTable();
                lichSu = new DataTable();
                ViewBag.Loi = "Không tải được dữ liệu từ cơ sở dữ liệu.";
            }
            ViewBag.LichSu = lichSu;
            return View(cho);
        }

        public ActionResult Preview(string id)
        {
            var vm = KiemKeQueries.Load(_db, id);
            if (vm == null) return HttpNotFound();
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Apply(string id)
        {
            var user = CurrentUser.Get(HttpContext);
            try
            {
                var t = _db.Query("EXEC dbo.sp_DieuChinhTonKho @MaPhieuKiemKe = @ma, @MaNVThucHien = @nv",
                    P("@ma", SqlDbType.VarChar, 20, id), P("@nv", SqlDbType.VarChar, 20, user.MaNV));
                TempData["Ok"] = t.Rows.Count > 0 ? Convert.ToString(t.Rows[0][0]) : "Điều chỉnh tồn kho thành công.";
                return RedirectToAction("Index");
            }
            catch (SqlException ex)
            {
                TempData["Err"] = ex.Number >= 50000 ? ex.Message : "Không điều chỉnh được do lỗi cơ sở dữ liệu.";
                return RedirectToAction("Preview", new { id });
            }
        }
    }
}