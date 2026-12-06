using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>Danh mục nhân viên (vai trò quyết định quyền đăng nhập). Quyền: QuanLy (AccessPolicy "nhanvien").</summary>
    public class NhanVienController : DanhMucControllerBase
    {
        private static readonly string[] VaiTroHopLe = { "QuanLy", "NhanVienKho", "NhanVienBanHang", "DuocSi" };
        private static readonly string[] TrangThaiHopLe = { "DangLam", "NgungLam" };

        public ActionResult Index(string q, string vaiTro, string trangThai)
        {
            var vt = Array.IndexOf(VaiTroHopLe, vaiTro) >= 0 ? vaiTro : null;
            var tt = Array.IndexOf(TrangThaiHopLe, trangThai) >= 0 ? trangThai : null;
            ViewBag.Q = q;
            ViewBag.VaiTro = vt ?? "";
            ViewBag.TrangThai = tt ?? "";
            DataTable data;
            try
            {
                data = Db.Query(
                    "SELECT TOP (500) n.MaNV, n.HoTen, n.SoDienThoai, n.VaiTro, n.TrangThai, t.TenDangNhap " +
                    "FROM dbo.NhanVien n LEFT JOIN dbo.TaiKhoan t ON t.MaNV = n.MaNV " +
                    "WHERE (@q IS NULL OR n.HoTen LIKE @q OR n.MaNV LIKE @q OR n.SoDienThoai LIKE @q) " +
                    "AND (@vt IS NULL OR n.VaiTro = @vt) AND (@tt IS NULL OR n.TrangThai = @tt) ORDER BY n.MaNV",
                    LikeParam("@q", q), P("@vt", SqlDbType.NVarChar, 50, vt), P("@tt", SqlDbType.NVarChar, 20, tt));
            }
            catch (SqlException)
            {
                data = new DataTable();
                ViewBag.Loi = "Không tải được dữ liệu từ cơ sở dữ liệu.";
            }
            return View(data);
        }

        public ActionResult Create() { return View("Form", new NhanVienFormViewModel { TrangThai = "DangLam" }); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(NhanVienFormViewModel m)
        {
            m.IsEdit = false;
            if (Array.IndexOf(VaiTroHopLe, m.VaiTro) < 0) ModelState.AddModelError("VaiTro", "Vai trò không hợp lệ.");
            if (!ModelState.IsValid) return View("Form", m);

            string ma = null;
            var err = RunTx((c, tx) =>
            {
                ma = SqlWriteRepository.NextCode(c, tx, "NhanVien", "MaNV", "NV");
                ExecN(c, tx, "INSERT dbo.NhanVien(MaNV, HoTen, SoDienThoai, VaiTro, TrangThai) VALUES(@ma, @ten, @sdt, @vt, N'DangLam')",
                    P("@ma", SqlDbType.VarChar, 20, ma),
                    P("@ten", SqlDbType.NVarChar, 150, m.HoTen.Trim()),
                    P("@sdt", SqlDbType.VarChar, 20, Text(m.SoDienThoai)),
                    P("@vt", SqlDbType.NVarChar, 50, m.VaiTro));
                return null;
            });

            if (err != null) { ModelState.AddModelError("", err); return View("Form", m); }
            Ok("Đã thêm nhân viên " + ma + ". Vào mục Tài khoản để cấp tài khoản đăng nhập.");
            return RedirectToAction("Index");
        }

        public ActionResult Edit(string id)
        {
            var t = Db.Query("SELECT MaNV, HoTen, SoDienThoai, VaiTro, TrangThai FROM dbo.NhanVien WHERE MaNV = @id", P("@id", SqlDbType.VarChar, 20, id ?? ""));
            if (t.Rows.Count == 0) return HttpNotFound();
            var r = t.Rows[0];
            return View("Form", new NhanVienFormViewModel
            {
                IsEdit = true,
                MaNV = S(r, "MaNV"),
                HoTen = S(r, "HoTen"),
                SoDienThoai = S(r, "SoDienThoai"),
                VaiTro = S(r, "VaiTro"),
                TrangThai = S(r, "TrangThai")
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(NhanVienFormViewModel m)
        {
            m.IsEdit = true;
            if (Array.IndexOf(VaiTroHopLe, m.VaiTro) < 0) ModelState.AddModelError("VaiTro", "Vai trò không hợp lệ.");
            if (Array.IndexOf(TrangThaiHopLe, m.TrangThai) < 0) ModelState.AddModelError("TrangThai", "Trạng thái không hợp lệ.");
            var me = CurrentUser.Get(HttpContext);
            if (me != null && me.MaNV == m.MaNV && (m.VaiTro != "QuanLy" || m.TrangThai != "DangLam"))
                ModelState.AddModelError("", "Bạn không thể tự hạ quyền hoặc cho chính mình nghỉ làm.");
            if (!ModelState.IsValid) return View("Form", m);

            var err = RunTx((c, tx) =>
            {
                var n = ExecN(c, tx, "UPDATE dbo.NhanVien SET HoTen = @ten, SoDienThoai = @sdt, VaiTro = @vt, TrangThai = @tt WHERE MaNV = @ma",
                    P("@ten", SqlDbType.NVarChar, 150, m.HoTen.Trim()),
                    P("@sdt", SqlDbType.VarChar, 20, Text(m.SoDienThoai)),
                    P("@vt", SqlDbType.NVarChar, 50, m.VaiTro),
                    P("@tt", SqlDbType.NVarChar, 20, m.TrangThai),
                    P("@ma", SqlDbType.VarChar, 20, m.MaNV));
                return n == 0 ? "Không tìm thấy nhân viên." : null;
            });

            if (err != null) { ModelState.AddModelError("", err); return View("Form", m); }
            Ok("Đã cập nhật nhân viên " + m.MaNV + ". Thay đổi vai trò có hiệu lực ở lần đăng nhập kế tiếp của người đó.");
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DoiTrangThai(string id)
        {
            var me = CurrentUser.Get(HttpContext);
            if (me != null && me.MaNV == id) { Fail("Bạn không thể tự cho mình nghỉ làm."); return RedirectToAction("Index"); }

            var err = RunTx((c, tx) =>
            {
                var n = ExecN(c, tx,
                    "UPDATE dbo.NhanVien SET TrangThai = CASE TrangThai WHEN N'DangLam' THEN N'NgungLam' ELSE N'DangLam' END WHERE MaNV = @id",
                    P("@id", SqlDbType.VarChar, 20, id));
                return n == 0 ? "Không tìm thấy nhân viên." : null;
            });
            if (err != null) Fail(err); else Ok("Đã đổi trạng thái làm việc của " + id + ".");
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            var me = CurrentUser.Get(HttpContext);
            if (me != null && me.MaNV == id) { Fail("Bạn không thể xóa chính mình."); return RedirectToAction("Index"); }

            var err = RunTx((c, tx) =>
            {
                if (Count(c, tx, "SELECT COUNT(*) FROM dbo.TaiKhoan WHERE MaNV = @id", P("@id", SqlDbType.VarChar, 20, id)) > 0)
                    return "Nhân viên còn tài khoản đăng nhập. Hãy xóa tài khoản trước.";
                var n = ExecN(c, tx, "DELETE FROM dbo.NhanVien WHERE MaNV = @id", P("@id", SqlDbType.VarChar, 20, id));
                return n == 0 ? "Không tìm thấy nhân viên." : null;
            }, "Nhân viên đã có phiếu nhập, hóa đơn hoặc kiểm kê nên không xóa được. Hãy chuyển sang \"Ngừng làm\".");
            if (err != null) Fail(err); else Ok("Đã xóa nhân viên " + id + ".");
            return RedirectToAction("Index");
        }
    }
}