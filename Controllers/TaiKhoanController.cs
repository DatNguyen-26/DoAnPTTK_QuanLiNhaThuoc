using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>Tài khoản đăng nhập. Mật khẩu luôn lưu qua PasswordHasher (PBKDF2). Quyền: QuanLy (AccessPolicy "taikhoan").</summary>
    public class TaiKhoanController : DanhMucControllerBase
    {
        private static readonly string[] TrangThaiHopLe = { "HoatDong", "Khoa" };
        private const string TrungTen = "Tên đăng nhập đã tồn tại hoặc nhân viên này đã có tài khoản.";
        private const string NvNghiLam = "Nhân viên đã nghỉ làm, không thể kích hoạt hoặc mở khóa tài khoản.";

        public ActionResult Index(string q)
        {
            ViewBag.Q = q;
            DataTable data;
            try
            {
                data = Db.Query(
                    "SELECT t.MaTaiKhoan, t.TenDangNhap, t.MaNV, n.HoTen, n.VaiTro, t.TrangThai, t.NgayTao, n.TrangThai AS TrangThaiNV " +
                    "FROM dbo.TaiKhoan t JOIN dbo.NhanVien n ON n.MaNV = t.MaNV " +
                    "WHERE (@q IS NULL OR t.TenDangNhap LIKE @q OR n.HoTen LIKE @q OR t.MaNV LIKE @q) ORDER BY t.MaTaiKhoan",
                    LikeParam("@q", q));
            }
            catch (SqlException)
            {
                data = new DataTable();
                ViewBag.Loi = "Không tải được dữ liệu từ cơ sở dữ liệu.";
            }
            return View(data);
        }

        // ---------- Tạo ----------
        public ActionResult Create() { return View("Form", FillNv(new TaiKhoanFormViewModel())); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(TaiKhoanFormViewModel m)
        {
            m.IsEdit = false;
            if (string.IsNullOrWhiteSpace(m.MaNV)) ModelState.AddModelError("MaNV", "Chọn nhân viên.");
            if (string.IsNullOrWhiteSpace(m.TenDangNhap) && ModelState.IsValidField("TenDangNhap"))
                ModelState.AddModelError("TenDangNhap", "Nhập tên đăng nhập.");
            var pw = CheckPassword(m.MatKhau, m.XacNhanMatKhau, m.TenDangNhap);
            if (pw != null) ModelState.AddModelError("MatKhau", pw);
            if (!ModelState.IsValid) return View("Form", FillNv(m));

            var ten = m.TenDangNhap.Trim();
            string ma = null;
            var err = RunTx((c, tx) =>
            {
                var st = Scalar(c, tx, "SELECT TrangThai FROM dbo.NhanVien WHERE MaNV = @n", P("@n", SqlDbType.VarChar, 20, m.MaNV)) as string;
                if (st == null) return "Nhân viên không tồn tại.";
                if (st != "DangLam") return "Nhân viên đã nghỉ làm, không cấp tài khoản được.";
                if (Count(c, tx, "SELECT COUNT(*) FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE MaNV = @n", P("@n", SqlDbType.VarChar, 20, m.MaNV)) > 0)
                    return "Nhân viên này đã có tài khoản.";
                if (Count(c, tx, "SELECT COUNT(*) FROM dbo.TaiKhoan WHERE TenDangNhap = @u", P("@u", SqlDbType.VarChar, 100, ten)) > 0)
                    return "Tên đăng nhập đã tồn tại.";

                ma = SqlWriteRepository.NextCode(c, tx, "TaiKhoan", "MaTaiKhoan", "TK");
                ExecN(c, tx, "INSERT dbo.TaiKhoan(MaTaiKhoan, TenDangNhap, MatKhauHash, MaNV) VALUES(@ma, @u, @h, @n)",
                    P("@ma", SqlDbType.VarChar, 20, ma),
                    P("@u", SqlDbType.VarChar, 100, ten),
                    P("@h", SqlDbType.NVarChar, 255, PasswordHasher.Hash(m.MatKhau)),
                    P("@n", SqlDbType.VarChar, 20, m.MaNV));
                return null;
            }, null, TrungTen);

            if (err != null) { ModelState.AddModelError("", err); return View("Form", FillNv(m)); }
            Ok("Đã tạo tài khoản " + ten + " (" + ma + ").");
            return RedirectToAction("Index");
        }

        // ---------- Sửa (tên đăng nhập, trạng thái) ----------
        public ActionResult Edit(string id)
        {
            var m = new TaiKhoanFormViewModel { IsEdit = true, MaTaiKhoan = id };
            if (!LoadEdit(m, true)) return HttpNotFound();
            return View("Form", m);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(TaiKhoanFormViewModel m)
        {
            m.IsEdit = true;
            if (string.IsNullOrWhiteSpace(m.TenDangNhap) && ModelState.IsValidField("TenDangNhap"))
                ModelState.AddModelError("TenDangNhap", "Nhập tên đăng nhập.");
            if (Array.IndexOf(TrangThaiHopLe, m.TrangThai) < 0) ModelState.AddModelError("TrangThai", "Trạng thái không hợp lệ.");
            var me = CurrentUser.Get(HttpContext);
            if (me != null && me.MaTaiKhoan == m.MaTaiKhoan && m.TrangThai == "Khoa")
                ModelState.AddModelError("TrangThai", "Bạn không thể tự khóa tài khoản của mình.");
            if (!ModelState.IsValid) { LoadEdit(m, false); return View("Form", m); }

            var ten = m.TenDangNhap.Trim();
            var err = RunTx((c, tx) =>
            {
                if (m.TrangThai == "HoatDong")
                {
                    var st = NvTrangThai(c, tx, m.MaTaiKhoan);
                    if (st != null && st != "DangLam") return NvNghiLam;
                }

                var n = ExecN(c, tx, "UPDATE dbo.TaiKhoan SET TenDangNhap = @u, TrangThai = @tt WHERE MaTaiKhoan = @ma",
                    P("@u", SqlDbType.VarChar, 100, ten),
                    P("@tt", SqlDbType.NVarChar, 20, m.TrangThai),
                    P("@ma", SqlDbType.VarChar, 20, m.MaTaiKhoan));
                return n == 0 ? "Không tìm thấy tài khoản." : null;
            }, null, "Tên đăng nhập đã tồn tại.");

            if (err != null) { ModelState.AddModelError("", err); LoadEdit(m, false); return View("Form", m); }
            Ok("Đã cập nhật tài khoản " + ten + ".");
            return RedirectToAction("Index");
        }

        // ---------- Đặt lại mật khẩu ----------
        public ActionResult ResetPassword(string id)
        {
            var m = new DatLaiMatKhauViewModel { MaTaiKhoan = id };
            if (!LoadTen(m)) return HttpNotFound();
            return View(m);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult ResetPassword(DatLaiMatKhauViewModel m)
        {
            if (!LoadTen(m)) return HttpNotFound();
            var pw = CheckPassword(m.MatKhauMoi, m.XacNhan, m.TenDangNhap);
            if (pw != null) ModelState.AddModelError("MatKhauMoi", pw);
            if (!ModelState.IsValid) return View(m);

            var err = RunTx((c, tx) =>
            {
                var n = ExecN(c, tx, "UPDATE dbo.TaiKhoan SET MatKhauHash = @h WHERE MaTaiKhoan = @ma",
                    P("@h", SqlDbType.NVarChar, 255, PasswordHasher.Hash(m.MatKhauMoi)),
                    P("@ma", SqlDbType.VarChar, 20, m.MaTaiKhoan));
                return n == 0 ? "Không tìm thấy tài khoản." : null;
            });
            if (err != null) { ModelState.AddModelError("", err); return View(m); }
            Ok("Đã đặt lại mật khẩu cho " + m.TenDangNhap + ". Phiên đăng nhập cũ của tài khoản này sẽ bị thu hồi.");
            return RedirectToAction("Index");
        }

        // ---------- Khóa / mở khóa / xóa ----------
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DoiTrangThai(string id)
        {
            var me = CurrentUser.Get(HttpContext);
            if (me != null && me.MaTaiKhoan == id) { Fail("Bạn không thể tự khóa tài khoản của mình."); return RedirectToAction("Index"); }

            var err = RunTx((c, tx) =>
            {
                var hienTai = Scalar(c, tx,
                    "SELECT TrangThai FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE MaTaiKhoan = @id",
                    P("@id", SqlDbType.VarChar, 20, id ?? "")) as string;
                if (hienTai == null) return "Không tìm thấy tài khoản.";

                var moi = hienTai == "HoatDong" ? "Khoa" : "HoatDong";
                if (moi == "HoatDong")
                {
                    var st = NvTrangThai(c, tx, id);
                    if (st != null && st != "DangLam") return NvNghiLam;
                }

                ExecN(c, tx, "UPDATE dbo.TaiKhoan SET TrangThai = @tt WHERE MaTaiKhoan = @id",
                    P("@tt", SqlDbType.NVarChar, 20, moi),
                    P("@id", SqlDbType.VarChar, 20, id));
                return null;
            });
            if (err != null) Fail(err); else Ok("Đã đổi trạng thái tài khoản " + id + ".");
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            var me = CurrentUser.Get(HttpContext);
            if (me != null && me.MaTaiKhoan == id) { Fail("Bạn không thể xóa tài khoản của chính mình."); return RedirectToAction("Index"); }

            var err = RunTx((c, tx) =>
            {
                var n = ExecN(c, tx, "DELETE FROM dbo.TaiKhoan WHERE MaTaiKhoan = @id", P("@id", SqlDbType.VarChar, 20, id));
                return n == 0 ? "Không tìm thấy tài khoản." : null;
            });
            if (err != null) Fail(err); else Ok("Đã xóa tài khoản " + id + ".");
            return RedirectToAction("Index");
        }

        // ---------- Hàm phụ ----------
        private static string CheckPassword(string pw, string confirm, string user)
        {
            if (string.IsNullOrEmpty(pw)) return "Nhập mật khẩu.";
            if (pw.Length < 8 || pw.Length > 100) return "Mật khẩu dài 8–100 ký tự.";
            if (!pw.Any(char.IsLetter) || !pw.Any(char.IsDigit)) return "Mật khẩu phải có cả chữ và số.";
            if (pw != confirm) return "Mật khẩu nhập lại không khớp.";
            if (!string.IsNullOrEmpty(user) && pw.Equals(user.Trim(), StringComparison.OrdinalIgnoreCase)) return "Mật khẩu không được trùng tên đăng nhập.";
            return null;
        }

        /// <summary>Trạng thái nhân viên của tài khoản (DangLam/NgungLam); null nếu không tìm thấy tài khoản.</summary>
        private static string NvTrangThai(SqlConnection c, SqlTransaction tx, string maTaiKhoan)
        {
            return Scalar(c, tx,
                "SELECT n.TrangThai FROM dbo.TaiKhoan t JOIN dbo.NhanVien n ON n.MaNV = t.MaNV WHERE t.MaTaiKhoan = @id",
                P("@id", SqlDbType.VarChar, 20, maTaiKhoan ?? "")) as string;
        }

        private TaiKhoanFormViewModel FillNv(TaiKhoanFormViewModel m)
        {
            var t = Db.Query(
                "SELECT n.MaNV, n.HoTen, n.VaiTro FROM dbo.NhanVien n WHERE n.TrangThai = N'DangLam' " +
                "AND NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan k WHERE k.MaNV = n.MaNV) ORDER BY n.HoTen");
            m.DanhSachNV = t.Rows.Cast<DataRow>().Select(r => new SelectListItem
            {
                Value = Convert.ToString(r["MaNV"]),
                Text = Convert.ToString(r["HoTen"]) + " (" + DanhMucUi.Nhan(Convert.ToString(r["VaiTro"])) + ")"
            }).ToList();
            return m;
        }

        private bool LoadEdit(TaiKhoanFormViewModel m, bool fillFields)
        {
            var t = Db.Query(
                "SELECT t.TenDangNhap, t.TrangThai, t.MaNV, n.HoTen, n.VaiTro FROM dbo.TaiKhoan t JOIN dbo.NhanVien n ON n.MaNV = t.MaNV WHERE t.MaTaiKhoan = @id",
                P("@id", SqlDbType.VarChar, 20, m.MaTaiKhoan ?? ""));
            if (t.Rows.Count == 0) return false;
            var r = t.Rows[0];
            m.MaNV = S(r, "MaNV");
            m.HoTenNV = S(r, "HoTen");
            m.VaiTroNV = S(r, "VaiTro");
            if (fillFields) { m.TenDangNhap = S(r, "TenDangNhap"); m.TrangThai = S(r, "TrangThai"); }
            return true;
        }

        private bool LoadTen(DatLaiMatKhauViewModel m)
        {
            var t = Db.Query("SELECT TenDangNhap FROM dbo.TaiKhoan WHERE MaTaiKhoan = @id", P("@id", SqlDbType.VarChar, 20, m.MaTaiKhoan ?? ""));
            if (t.Rows.Count == 0) return false;
            m.TenDangNhap = S(t.Rows[0], "TenDangNhap");
            return true;
        }
    }
}