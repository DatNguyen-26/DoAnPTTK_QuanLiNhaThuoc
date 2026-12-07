using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using System.Web;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class StoreAccountController : Controller
    {
        private const string SessionKey = "StoreCustomer";
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        [AllowAnonymous]
        public ActionResult Register(string returnUrl)
        {
            return RedirectToAction("Register", "Account", new { returnUrl });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult Register(StoreRegisterViewModel model, string returnUrl)
        {
            return RedirectToAction("Register", "Account", new { returnUrl });
        }
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult Login(StoreLoginViewModel model)
        {
            return RedirectToAction("Login", "Account", new { returnUrl = model == null ? null : model.ReturnUrl });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            Session.Remove(SessionKey);
            return RedirectToAction("Index", "Storefront");
        }

        [AllowAnonymous]
        public ActionResult Orders()
        {
            if (Customer == null) return RedirectToAction("Login", new { returnUrl = Url.Action("Orders") });
            var orders = _read.Query(
                "SELECT p.MaPhieuTiepNhan MaDonHang,p.NgayTiepNhan NgayDat,p.TrangThai,COALESCE(h.TongTien,(SELECT SUM(c.SoLuongYeuCau*c.DonGiaLucDat) FROM dbo.ChiTietPhieuTiepNhan c WHERE c.MaPhieuTiepNhan=p.MaPhieuTiepNhan),0) TongTien,p.PhuongThucThanhToan,h.MaHoaDon, " +
                "CASE WHEN h.TrangThai=N'DaThanhToan' THEN N'DaThanhToan' WHEN h.TrangThai=N'ChoThanhToan' THEN N'ChoThanhToan' ELSE N'ChuaThanhToan' END TrangThaiThanhToan " +
                "FROM dbo.PhieuTiepNhan p LEFT JOIN dbo.HoaDon h ON h.MaPhieuTiepNhan=p.MaPhieuTiepNhan WHERE p.MaKH=@id AND p.LaDonTrucTuyen=1 ORDER BY p.NgayTiepNhan DESC",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = Customer.MaKH });
            return View(new StoreOrderListViewModel { Orders = orders });
        }

        [AllowAnonymous]
        [ActionName("Profile")]
        public ActionResult EditProfile()
        {
            if (Customer == null) return RedirectToAction("Login", new { returnUrl = Url.Action("Profile") });
            var rows = _read.Query("SELECT k.TenKH,k.SoDienThoai,k.DiaChi,a.Email FROM dbo.KhachHang k JOIN dbo.TaiKhoan a ON a.MaKH=k.MaKH WHERE k.MaKH=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = Customer.MaKH });
            if (rows.Rows.Count == 0) return HttpNotFound();
            var r = rows.Rows[0]; ViewBag.Customer = Customer; ViewBag.CartCount = 0; ViewBag.Title = "Thông tin cá nhân";
            return View(new StoreProfileViewModel { HoTen = Convert.ToString(r["TenKH"]), SoDienThoai = Convert.ToString(r["SoDienThoai"]), DiaChi = Convert.ToString(r["DiaChi"]), Email = Convert.ToString(r["Email"]) });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        [ActionName("Profile")]
        public ActionResult EditProfile(StoreProfileViewModel model)
        {
            if (Customer == null) return RedirectToAction("Login", new { returnUrl = Url.Action("Profile") });
            if (!ModelState.IsValid) { ViewBag.Customer = Customer; ViewBag.Title = "Thông tin cá nhân"; return View("Profile", model); }
            try
            {
                _write.InTransaction((connection, tx) =>
                {
                    if (Convert.ToInt32(SqlHelper.Scalar(connection, tx,
                        "SELECT COUNT(*) FROM dbo.TaiKhoan WITH(UPDLOCK,HOLDLOCK) WHERE Email=@email AND MaKH<>@id",
                        new SqlParameter("@email", SqlDbType.NVarChar, 254) { Value = model.Email.Trim() }, new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = Customer.MaKH })) > 0)
                        throw new InvalidOperationException("Email đã được tài khoản khác sử dụng.");
                    SqlHelper.Exec(connection, tx,
                        "UPDATE dbo.KhachHang SET TenKH=@name,SoDienThoai=@phone,DiaChi=@address WHERE MaKH=@id; UPDATE dbo.TaiKhoan SET Email=@email WHERE MaKH=@id",
                        new SqlParameter("@name", SqlDbType.NVarChar, 150) { Value = model.HoTen.Trim() }, new SqlParameter("@phone", SqlDbType.VarChar, 20) { Value = model.SoDienThoai.Trim() },
                        new SqlParameter("@address", SqlDbType.NVarChar, 300) { Value = (object)model.DiaChi ?? DBNull.Value }, new SqlParameter("@email", SqlDbType.NVarChar, 254) { Value = model.Email.Trim() },
                        new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = Customer.MaKH });
                    return true;
                });
                Customer.HoTen = model.HoTen.Trim(); Customer.Email = model.Email.Trim();
                Session[SessionKey] = Customer; TempData["StoreSuccess"] = "Đã cập nhật thông tin cá nhân.";
                return RedirectToAction("Profile");
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); ViewBag.Customer = Customer; ViewBag.Title = "Thông tin cá nhân"; return View("Profile", model); }
            catch (SqlException) { ModelState.AddModelError("", "Không lưu được thông tin lúc này."); ViewBag.Customer = Customer; ViewBag.Title = "Thông tin cá nhân"; return View("Profile", model); }
        }

        [AllowAnonymous]
        public ActionResult ChangePassword()
        {
            if (Customer == null) return RedirectToAction("Login", new { returnUrl = Url.Action("ChangePassword") });
            ViewBag.Customer = Customer; ViewBag.Title = "Đổi mật khẩu";
            return View(new StorePasswordViewModel());
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult ChangePassword(StorePasswordViewModel model)
        {
            if (Customer == null) return RedirectToAction("Login", new { returnUrl = Url.Action("ChangePassword") });
            ViewBag.Customer = Customer; ViewBag.Title = "Đổi mật khẩu";
            if (!ModelState.IsValid) return View(model);
            try
            {
                var hash = Convert.ToString(_read.Scalar("SELECT MatKhauHash FROM dbo.TaiKhoan WHERE MaKH=@id AND TrangThai=N'HoatDong'", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = Customer.MaKH }));
                if (!PasswordHasher.Verify(model.MatKhauHienTai, hash)) { ModelState.AddModelError("MatKhauHienTai", "Mật khẩu hiện tại không đúng."); return View(model); }
                _write.Execute("UPDATE dbo.TaiKhoan SET MatKhauHash=@hash WHERE MaKH=@id", new SqlParameter("@hash", SqlDbType.NVarChar, 255) { Value = PasswordHasher.Hash(model.MatKhauMoi) }, new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = Customer.MaKH });
                TempData["StoreSuccess"] = "Đã đổi mật khẩu."; return RedirectToAction("Profile");
            }
            catch (SqlException) { ModelState.AddModelError("", "Không đổi được mật khẩu lúc này."); return View(model); }
        }

        [AllowAnonymous]
        public ActionResult Order(string id)
        {
            if (Customer == null) return RedirectToAction("Login", new { returnUrl = Url.Action("Orders") });
            var order = _read.Query(
                "SELECT p.MaPhieuTiepNhan MaDonHang,p.NgayTiepNhan NgayDat,p.TrangThai,COALESCE(h.TongTien,(SELECT SUM(c.SoLuongYeuCau*c.DonGiaLucDat) FROM dbo.ChiTietPhieuTiepNhan c WHERE c.MaPhieuTiepNhan=p.MaPhieuTiepNhan),0) TongTien,p.TenNguoiNhan,p.SoDienThoaiNhan,p.DiaChiNhan,p.GhiChu,p.PhuongThucThanhToan,h.MaHoaDon, " +
                "CASE WHEN h.TrangThai=N'DaThanhToan' THEN N'DaThanhToan' WHEN h.TrangThai=N'ChoThanhToan' THEN N'ChoThanhToan' ELSE N'ChuaThanhToan' END TrangThaiThanhToan " +
                "FROM dbo.PhieuTiepNhan p LEFT JOIN dbo.HoaDon h ON h.MaPhieuTiepNhan=p.MaPhieuTiepNhan WHERE p.MaKH=@customer AND p.MaPhieuTiepNhan=@id AND p.LaDonTrucTuyen=1",
                new SqlParameter("@customer", SqlDbType.VarChar, 20) { Value = Customer.MaKH },
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (order.Rows.Count == 0) return HttpNotFound();
            ViewBag.Lines = _read.Query("SELECT c.MaThuoc,t.TenThuoc AS TenThuocLucDat,c.SoLuongYeuCau AS SoLuong,c.DonGiaLucDat AS DonGia,c.SoLuongYeuCau*c.DonGiaLucDat AS ThanhTien FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaPhieuTiepNhan=@id ORDER BY t.TenThuoc", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.History = _read.Query("SELECT p.TrangThai,p.NgayTiepNhan AS ThoiGian,p.GhiChu,n.HoTen FROM dbo.PhieuTiepNhan p LEFT JOIN dbo.NhanVien n ON n.MaNV=p.MaNV WHERE p.MaPhieuTiepNhan=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            return View(order.Rows[0]);
        }

        public static StoreCustomer Get(System.Web.HttpContextBase context)
        {
            return context == null || context.Session == null ? null : context.Session[SessionKey] as StoreCustomer;
        }

        public static void SetCustomer(System.Web.HttpContextBase context, StoreCustomer customer)
        {
            if (context != null && context.Session != null) context.Session[SessionKey] = customer;
        }

        private StoreCustomer Customer { get { return Get(HttpContext); } }

        private ActionResult RedirectToLocal(string url)
        {
            return !string.IsNullOrWhiteSpace(url) && Url.IsLocalUrl(url) ? (ActionResult)Redirect(url) : RedirectToAction("Index", "Storefront");
        }
    }
}
