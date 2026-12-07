using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Web;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;

namespace DoAnPTTK_QuanLiNhaThuoc.Security
{
    public enum AppRole { None = 0, QuanLy, NhanVien, Kho, DuocSi }

    public sealed class AppUser
    {
        public string MaTaiKhoan { get; set; }
        public string TenDangNhap { get; set; }
        public string MaNV { get; set; }
        public string HoTen { get; set; }
        public string VaiTro { get; set; }   // nguyên văn trong DB, để hiển thị
        public AppRole Role { get; set; }
        public string PwdStamp { get; set; } // hash mật khẩu lúc đăng nhập; đổi mật khẩu => phiên cũ hết hiệu lực
    }

    public static class CurrentUser
    {
        private const string SessionKey = "AppUser";

        public static AppUser Get(HttpContextBase ctx)
        {
            return ctx == null || ctx.Session == null ? null : ctx.Session[SessionKey] as AppUser;
        }

        public static void Set(HttpContextBase ctx, AppUser user)
        {
            ctx.Session.Clear();
            ctx.Session[SessionKey] = user;
        }

        public static void SignOut(HttpContextBase ctx)
        {
            ctx.Session.Clear();
            ctx.Session.Abandon();
        }

        public static void ClearAuthentication(HttpContextBase ctx)
        {
            if (ctx != null && ctx.Session != null) ctx.Session.Remove(SessionKey);
        }

        /// <summary>
        /// Đối chiếu phiên với DB. Trả null nếu phiên còn hợp lệ (đồng thời cập nhật vai trò mới nếu bị đổi),
        /// hoặc mã lý do để chuyển về trang đăng nhập: "khoa", "vaitro", "matkhau".
        /// </summary>
        public static string Revalidate(HttpContextBase ctx, AppUser user)
        {
            var t = new SqlWriteRepository().Query(
                "SELECT t.TrangThai, t.MatKhauHash, n.TrangThai AS TrangThaiNV, n.VaiTro " +
                "FROM dbo.TaiKhoan t JOIN dbo.NhanVien n ON n.MaNV = t.MaNV " +
                "WHERE t.MaTaiKhoan = @tk AND t.MaNV = @nv",
                new SqlParameter("@tk", SqlDbType.VarChar, 20) { Value = user.MaTaiKhoan ?? "" },
                new SqlParameter("@nv", SqlDbType.VarChar, 20) { Value = user.MaNV ?? "" });

            if (t.Rows.Count != 1) return "khoa"; // tài khoản đã bị xóa hoặc không còn liên kết nhân viên
            var r = t.Rows[0];

            if (!IsActive(Convert.ToString(r["TrangThai"])) ||
                Normalize(Convert.ToString(r["TrangThaiNV"])) == "ngunglam") return "khoa";

            if (!string.Equals(user.PwdStamp, Convert.ToString(r["MatKhauHash"]), StringComparison.Ordinal)) return "matkhau";

            var vaiTro = Convert.ToString(r["VaiTro"]);
            var role = ParseRole(vaiTro);
            if (role == AppRole.None) return "vaitro";

            if (role != user.Role)
            {
                user.Role = role;
                user.VaiTro = vaiTro;
                ctx.Session[SessionKey] = user; // áp dụng vai trò mới ngay
            }
            return null;
        }

        /// <summary>Bỏ dấu, bỏ khoảng trắng/ký tự lạ, chữ thường: "Nhân viên kho" -> "nhanvienkho".</summary>
        public static string Normalize(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var sb = new StringBuilder();
            foreach (var ch in s.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            return sb.ToString();
        }

        /// <summary>Vai trò trong DB: QuanLy, NhanVienKho, NhanVienBanHang, DuocSi.</summary>
        public static AppRole ParseRole(string vaiTro)
        {
            switch (Normalize(vaiTro))
            {
                case "quanly": return AppRole.QuanLy;
                case "nhanvienkho": return AppRole.Kho;
                case "nhanvienbanhang": return AppRole.NhanVien;
                case "duocsi": return AppRole.DuocSi;
                default: return AppRole.None;
            }
        }

        /// <summary>Giá trị "đang hoạt động" lấy từ Web.config (appSettings "TaiKhoan.TrangThaiHoatDong"). Mặc định HoatDong.</summary>
        public static bool IsActive(string trangThai)
        {
            var configured = ConfigurationManager.AppSettings["TaiKhoan.TrangThaiHoatDong"] ?? "HoatDong";
            var allowed = configured.Split(',').Select(Normalize).Where(x => x.Length > 0);
            return allowed.Contains(Normalize(trangThai));
        }
    }
}