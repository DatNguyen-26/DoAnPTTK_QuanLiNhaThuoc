using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.Caching;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class AccountController : Controller
    {
        private const int MaxFails = 5;
        private const int LockMinutes = 5;
        // Hash giả để tên đăng nhập không tồn tại cũng tốn thời gian như tên đúng (chống dò tài khoản qua thời gian phản hồi).
        private static readonly string DummyHash = PasswordHasher.Hash("dummy-password-not-used");
        private readonly SqlWriteRepository _db = new SqlWriteRepository();

        private sealed class FailState
        {
            public int Count;
            public DateTime ExpiresUtc;
        }

        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            if (CurrentUser.Get(HttpContext) != null) return RedirectToAction("Index", "Home");
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var name = model.TenDangNhap.Trim();
            if (FailCount(name) >= MaxFails)
            {
                ModelState.AddModelError("", "Đăng nhập sai quá nhiều lần. Vui lòng thử lại sau " + LockMinutes + " phút.");
                return View(model);
            }

            DataTable table;
            try
            {
                table = _db.Query(
                    "SELECT t.MaTaiKhoan, t.TenDangNhap, t.MatKhauHash, t.TrangThai, t.MaNV, n.HoTen, n.VaiTro, n.TrangThai AS TrangThaiNV " +
                    "FROM dbo.TaiKhoan t JOIN dbo.NhanVien n ON n.MaNV = t.MaNV WHERE t.TenDangNhap = @u",
                    new SqlParameter("@u", SqlDbType.VarChar, 100) { Value = name });
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Không kết nối được cơ sở dữ liệu. Kiểm tra lại cấu hình.");
                return View(model);
            }

            var row = table.Rows.Count == 1 ? table.Rows[0] : null;

            // Luôn chạy Verify (dùng hash giả nếu không có tài khoản) để thời gian phản hồi không lộ tài khoản có tồn tại hay không.
            var hash = row == null ? DummyHash : Convert.ToString(row["MatKhauHash"]);
            var passwordOk = PasswordHasher.Verify(model.MatKhau, hash);

            // Kiểm tra mật khẩu trước, để người lạ không dò được tài khoản nào tồn tại/bị khóa.
            if (row == null || !passwordOk)
            {
                RegisterFail(name);
                ModelState.AddModelError("", "Sai tên đăng nhập hoặc mật khẩu.");
                return View(model);
            }

            if (!CurrentUser.IsActive(Convert.ToString(row["TrangThai"])))
            {
                ModelState.AddModelError("", "Tài khoản đang bị khóa. Vui lòng liên hệ quản lý.");
                return View(model);
            }

            if (CurrentUser.Normalize(Convert.ToString(row["TrangThaiNV"])) == "ngunglam")
            {
                ModelState.AddModelError("", "Nhân viên này đã nghỉ làm, không thể đăng nhập.");
                return View(model);
            }

            var role = CurrentUser.ParseRole(Convert.ToString(row["VaiTro"]));
            if (role == AppRole.None)
            {
                ModelState.AddModelError("", "Vai trò của nhân viên chưa được cấu hình. Vui lòng liên hệ quản lý.");
                return View(model);
            }

            HttpRuntime.Cache.Remove(FailKey(name));
            CurrentUser.Set(HttpContext, new AppUser
            {
                MaTaiKhoan = Convert.ToString(row["MaTaiKhoan"]),
                TenDangNhap = Convert.ToString(row["TenDangNhap"]),
                MaNV = Convert.ToString(row["MaNV"]),
                HoTen = Convert.ToString(row["HoTen"]),
                VaiTro = Convert.ToString(row["VaiTro"]),
                Role = role
            });

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return Redirect(model.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            CurrentUser.SignOut(HttpContext);
            return RedirectToAction("Login");
        }

        /// <summary>
        /// CHỈ DÙNG KHI PHÁT TRIỂN (debug="true"): nút "Đặt mật khẩu demo" ở trang đăng nhập.
        /// Dữ liệu mẫu chỉ có hash giả nên chưa ai đăng nhập được; action này đặt 'Demo@123' cho các tài khoản chưa có hash thật.
        /// Đã đặt rồi thì chỉ thông báo, không đặt lại. XÓA action này (và nút trong Login.cshtml) trước khi bàn giao.
        /// </summary>
        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult SeedDemo()
        {
            if (!HttpContext.IsDebuggingEnabled) return HttpNotFound();
            try
            {
                var pending = Convert.ToInt32(_db.Scalar(
                    "SELECT COUNT(*) FROM dbo.TaiKhoan WHERE MatKhauHash IS NULL OR MatKhauHash NOT LIKE N'PBKDF2$%'"));
                if (pending == 0)
                {
                    TempData["DemoMsg"] = "Đã đặt mật khẩu rồi, không cần đặt lại. Bạn có thể đăng nhập ngay.";
                }
                else
                {
                    var n = _db.Execute(
                        "UPDATE dbo.TaiKhoan SET MatKhauHash = @h WHERE MatKhauHash IS NULL OR MatKhauHash NOT LIKE N'PBKDF2$%'",
                        new SqlParameter("@h", SqlDbType.NVarChar, 255) { Value = PasswordHasher.Hash("Demo@123") });
                    TempData["DemoMsg"] = "Đã đặt mật khẩu 'Demo@123' cho " + n + " tài khoản.";
                }
            }
            catch (Exception)
            {
                TempData["DemoErr"] = "Không kết nối được cơ sở dữ liệu. Kiểm tra lại connection string.";
            }
            return RedirectToAction("Login");
        }

        // Khóa theo cả tên đăng nhập và IP: người lạ gõ sai không khóa được tài khoản của người khác ở máy khác.
        private string FailKey(string user)
        {
            return "login-fail:" + user.ToLowerInvariant() + "|" + Request.UserHostAddress;
        }

        private int FailCount(string user)
        {
            var s = HttpRuntime.Cache[FailKey(user)] as FailState;
            return s == null ? 0 : s.Count;
        }

        private void RegisterFail(string user)
        {
            var key = FailKey(user);
            var s = HttpRuntime.Cache[key] as FailState;
            if (s == null)
            {
                s = new FailState { Count = 1, ExpiresUtc = DateTime.UtcNow.AddMinutes(LockMinutes) };
            }
            else
            {
                s.Count++; // giữ nguyên ExpiresUtc: hết hạn tính từ lần sai đầu tiên
            }
            HttpRuntime.Cache.Insert(key, s, null, s.ExpiresUtc, Cache.NoSlidingExpiration);
        }
    }
}