using System.Configuration;
using System.Linq;
using System.Text;
using System.Web;

namespace DoAnPTTK_QuanLiNhaThuoc.Security
{
    public enum AppRole { None = 0, QuanLy, NhanVien, Kho }

    public sealed class AppUser
    {
        public string MaTaiKhoan { get; set; }
        public string TenDangNhap { get; set; }
        public string MaNV { get; set; }
        public string HoTen { get; set; }
        public string VaiTro { get; set; }   // nguyên văn trong DB, để hiển thị
        public AppRole Role { get; set; }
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
                case "nhanvienbanhang":
                case "duocsi": return AppRole.NhanVien;   // dược sĩ làm tiếp nhận, đơn thuốc, bán hàng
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