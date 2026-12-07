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
        public ActionResult Register(string returnUrl)
        {
            if (CurrentUser.Get(HttpContext) != null) return RedirectToAction("Index", "BaoCao");
            if (StoreAccountController.Get(HttpContext) != null) return RedirectToAction("Index", "Storefront");
            ViewBag.ReturnUrl = returnUrl;
            return View("~/Views/StoreAccount/Register.cshtml", new StoreRegisterViewModel());
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult Register(StoreRegisterViewModel model, string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (CurrentUser.Get(HttpContext) != null) return RedirectToAction("Index", "BaoCao");
            if (StoreAccountController.Get(HttpContext) != null) return RedirectToAction("Index", "Storefront");
            if (!ModelState.IsValid) return View("~/Views/StoreAccount/Register.cshtml", model);

            try
            {
                var customer = _db.InTransaction((connection, tx) =>
                {
                    if (Convert.ToInt32(SqlHelper.Scalar(connection, tx,
                        "SELECT COUNT(*) FROM dbo.TaiKhoan WITH(UPDLOCK,HOLDLOCK) WHERE Email=@email OR TenDangNhap=@username",
                        new SqlParameter("@email", SqlDbType.NVarChar, 254) { Value = model.Email.Trim() },
                        new SqlParameter("@username", SqlDbType.NVarChar, 100) { Value = model.TenDangNhap.Trim() })) > 0)
                        throw new InvalidOperationException("Email hoặc tên đăng nhập đã được sử dụng.");

                    var customerId = SqlWriteRepository.NextCode(connection, tx, "KhachHang", "MaKH", "KH");
                    var accountId = SqlWriteRepository.NextCode(connection, tx, "TaiKhoan", "MaTaiKhoan", "TK");
                    SqlHelper.Exec(connection, tx,
                        "INSERT dbo.KhachHang(MaKH,TenKH,SoDienThoai) VALUES(@id,@name,@phone); " +
                        "INSERT dbo.TaiKhoan(MaTaiKhoan,MaKH,Email,TenDangNhap,MatKhauHash,TrangThai) VALUES(@account,@id,@email,@username,@hash,N'HoatDong')",
                        new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = customerId },
                        new SqlParameter("@account", SqlDbType.VarChar, 20) { Value = accountId },
                        new SqlParameter("@name", SqlDbType.NVarChar, 150) { Value = model.HoTen.Trim() },
                        new SqlParameter("@phone", SqlDbType.VarChar, 20) { Value = model.SoDienThoai.Trim() },
                        new SqlParameter("@email", SqlDbType.NVarChar, 254) { Value = model.Email.Trim() },
                        new SqlParameter("@username", SqlDbType.VarChar, 100) { Value = model.TenDangNhap.Trim() },
                        new SqlParameter("@hash", SqlDbType.NVarChar, 255) { Value = PasswordHasher.Hash(model.MatKhau) });
                    return new StoreCustomer { MaKH = customerId, HoTen = model.HoTen.Trim(), Email = model.Email.Trim() };
                });

                CurrentUser.ClearAuthentication(HttpContext);
                StoreAccountController.SetCustomer(HttpContext, customer);
                TempData["StoreSuccess"] = "Tài khoản đã được tạo.";
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
                return RedirectToAction("Index", "Storefront");
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
            catch (SqlException) { ModelState.AddModelError("", "Không thể tạo tài khoản. Kiểm tra thông tin và thử lại."); }

            return View("~/Views/StoreAccount/Register.cshtml", model);
        }

        [AllowAnonymous]
        public ActionResult Login(string returnUrl, string reason)
        {
            if (CurrentUser.Get(HttpContext) != null) return RedirectToAction("Index", "BaoCao");
            if (StoreAccountController.Get(HttpContext) != null) return RedirectToAction("Index", "Storefront");

            // Lý do bị đưa về trang đăng nhập (do AppAuthorize thu hồi phiên). Chỉ nhận mã cố định, không in lại chuỗi người dùng gửi.
            var message = ReasonMessage(reason);
            if (message != null) ModelState.AddModelError("", message);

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
                    "SELECT t.MaTaiKhoan, t.TenDangNhap, t.MatKhauHash, t.TrangThai, t.MaNV, t.MaKH, " +
                    "n.HoTen AS TenNV, n.VaiTro, n.TrangThai AS TrangThaiNV, k.TenKH, t.Email " +
                    "FROM dbo.TaiKhoan t LEFT JOIN dbo.NhanVien n ON n.MaNV = t.MaNV " +
                    "LEFT JOIN dbo.KhachHang k ON k.MaKH = t.MaKH WHERE t.TenDangNhap = @u",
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

            if (row["MaNV"] != DBNull.Value && CurrentUser.Normalize(Convert.ToString(row["TrangThaiNV"])) == "ngunglam")
            {
                ModelState.AddModelError("", "Nhân viên này đã nghỉ làm, không thể đăng nhập.");
                return View(model);
            }

            if (row["MaNV"] == DBNull.Value && row["MaKH"] != DBNull.Value)
            {
                HttpRuntime.Cache.Remove(FailKey(name));
                CurrentUser.ClearAuthentication(HttpContext);
                StoreAccountController.SetCustomer(HttpContext, new StoreCustomer
                {
                    MaKH = Convert.ToString(row["MaKH"]),
                    HoTen = Convert.ToString(row["TenKH"]),
                    Email = row["Email"] == DBNull.Value ? null : Convert.ToString(row["Email"])
                });
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return Redirect(model.ReturnUrl);
                return RedirectToAction("Index", "Storefront");
            }

            if (row["MaNV"] == DBNull.Value)
            {
                ModelState.AddModelError("", "Tài khoản chưa được liên kết với khách hàng hoặc nhân viên.");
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
                HoTen = Convert.ToString(row["TenNV"]),
                VaiTro = Convert.ToString(row["VaiTro"]),
                Role = role,
                PwdStamp = hash
            });

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return Redirect(model.ReturnUrl);
            return RedirectToAction("Index", "BaoCao");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            CurrentUser.SignOut(HttpContext);
            return RedirectToAction("Login");
        }

        private static string ReasonMessage(string reason)
        {
            switch (reason)
            {
                case "khoa": return "Tài khoản đã bị khóa hoặc nhân viên đã nghỉ làm. Vui lòng liên hệ quản lý.";
                case "vaitro": return "Vai trò của tài khoản chưa được cấu hình. Vui lòng liên hệ quản lý.";
                case "matkhau": return "Mật khẩu đã được thay đổi. Vui lòng đăng nhập lại.";
                default: return null;
            }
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