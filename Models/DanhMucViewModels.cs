using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace DoAnPTTK_QuanLiNhaThuoc.Models
{
    public class PostButtonModel
    {
        public PostButtonModel(string controller, string action, string id, string label, string css, string confirm)
        {
            Controller = controller; Action = action; Id = id; Label = label; Css = css; Confirm = confirm;
        }
        public string Controller { get; set; }
        public string Action { get; set; }
        public string Id { get; set; }
        public string Label { get; set; }
        public string Css { get; set; }
        public string Confirm { get; set; }
    }

    /// <summary>Nhãn tiếng Việt + màu badge cho các giá trị trạng thái/vai trò lưu trong DB.</summary>
    public static class DanhMucUi
    {
        public static string Nhan(string v)
        {
            switch (v)
            {
                case "DangKinhDoanh": return "Đang kinh doanh";
                case "NgungKinhDoanh": return "Ngừng kinh doanh";
                case "DangBan": return "Đang bán";
                case "TamNgung": return "Tạm ngừng";
                case "HetHan": return "Hết hạn";
                case "HuHong": return "Hư hỏng";
                case "ChoXuLy": return "Chờ xử lý";
                case "DangLam": return "Đang làm";
                case "NgungLam": return "Ngừng làm";
                case "HoatDong": return "Hoạt động";
                case "Khoa": return "Đã khóa";
                case "QuanLy": return "Quản lý";
                case "NhanVienKho": return "Nhân viên kho";
                case "NhanVienBanHang": return "Nhân viên bán hàng";
                case "DuocSi": return "Dược sĩ";
                default: return v;
            }
        }

        public static string Css(string v)
        {
            switch (v)
            {
                case "DangKinhDoanh": case "DangBan": case "DangLam": case "HoatDong": return "kho-badge-ok";
                case "TamNgung": case "ChoXuLy": return "kho-badge-wait";
                case "HetHan": case "HuHong": case "Khoa": return "kho-badge-err";
                default: return "kho-badge-off";
            }
        }

        public static List<SelectListItem> Items(params string[] values)
        {
            var l = new List<SelectListItem>();
            foreach (var v in values) l.Add(new SelectListItem { Value = v, Text = Nhan(v) });
            return l;
        }
    }

    public class ThuocFormViewModel
    {
        public bool IsEdit { get; set; }
        public string MaThuoc { get; set; }

        [Required(ErrorMessage = "Nhập tên thuốc."), StringLength(200, ErrorMessage = "Tối đa 200 ký tự.")]
        public string TenThuoc { get; set; }

        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
        public string HamLuong { get; set; }

        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
        public string DangBaoChe { get; set; }

        [Required(ErrorMessage = "Nhập đơn vị tính."), StringLength(50, ErrorMessage = "Tối đa 50 ký tự.")]
        public string DonViTinh { get; set; }

        [Required(ErrorMessage = "Nhập đơn giá bán."), Range(typeof(decimal), "0", "1000000000", ErrorMessage = "Đơn giá phải từ 0 đến 1.000.000.000.")]
        public decimal? DonGiaBan { get; set; }

        [StringLength(200, ErrorMessage = "Tối đa 200 ký tự.")]
        public string NhaSanXuat { get; set; }

        [StringLength(500, ErrorMessage = "Tối đa 500 ký tự.")]
        public string TacDung { get; set; }

        [StringLength(500, ErrorMessage = "Tối đa 500 ký tự.")]
        public string TacDungPhu { get; set; }

        public bool LaThuocKeDon { get; set; }
        public string TrangThai { get; set; }
    }

    public class LoThuocFormViewModel
    {
        public bool IsEdit { get; set; }
        public string MaLo { get; set; }

        [Required(ErrorMessage = "Chọn thuốc.")]
        public string MaThuoc { get; set; }

        public string TenThuoc { get; set; }   // chỉ để hiển thị khi sửa
        public int SoLuongTon { get; set; }     // chỉ để hiển thị khi sửa

        [Required(ErrorMessage = "Nhập số lô."), StringLength(50, ErrorMessage = "Tối đa 50 ký tự."),
         RegularExpression(@"^[A-Za-z0-9._/\-]+$", ErrorMessage = "Số lô chỉ gồm chữ không dấu, số và . _ / -")]
        public string SoLo { get; set; }

        [Required(ErrorMessage = "Nhập hạn sử dụng.")]
        public string HanSuDung { get; set; }   // yyyy-MM-dd

        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
        public string ViTriLuuTru { get; set; }

        public string TrangThai { get; set; }
        public List<SelectListItem> DanhSachThuoc { get; set; }
    }

    public class NhaCungCapFormViewModel
    {
        public bool IsEdit { get; set; }
        public string MaNCC { get; set; }

        [Required(ErrorMessage = "Nhập tên nhà cung cấp."), StringLength(200, ErrorMessage = "Tối đa 200 ký tự.")]
        public string TenNCC { get; set; }

        [StringLength(300, ErrorMessage = "Tối đa 300 ký tự.")]
        public string DiaChi { get; set; }

        [Required(ErrorMessage = "Nhập số điện thoại."), RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại gồm 10–11 chữ số, bắt đầu bằng 0.")]
        public string SoDienThoai { get; set; }

        [EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(150, ErrorMessage = "Tối đa 150 ký tự.")]
        public string Email { get; set; }
    }

    public class NhanVienFormViewModel
    {
        public bool IsEdit { get; set; }
        public string MaNV { get; set; }

        [Required(ErrorMessage = "Nhập họ tên."), StringLength(150, ErrorMessage = "Tối đa 150 ký tự.")]
        public string HoTen { get; set; }

        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại gồm 10–11 chữ số, bắt đầu bằng 0.")]
        public string SoDienThoai { get; set; }

        [Required(ErrorMessage = "Chọn vai trò.")]
        public string VaiTro { get; set; }

        public string TrangThai { get; set; }
    }

    public class TaiKhoanFormViewModel
    {
        public bool IsEdit { get; set; }
        public string MaTaiKhoan { get; set; }
        public string MaNV { get; set; }

        [Required(ErrorMessage = "Nhập tên đăng nhập."),
         RegularExpression(@"^[A-Za-z0-9_.]{3,50}$", ErrorMessage = "Tên đăng nhập 3–50 ký tự: chữ không dấu, số, dấu chấm hoặc gạch dưới.")]
        public string TenDangNhap { get; set; }

        public string MatKhau { get; set; }
        public string XacNhanMatKhau { get; set; }
        public string TrangThai { get; set; }

        public string HoTenNV { get; set; }     // chỉ để hiển thị khi sửa
        public string VaiTroNV { get; set; }
        public List<SelectListItem> DanhSachNV { get; set; }
    }

    public class DatLaiMatKhauViewModel
    {
        public string MaTaiKhoan { get; set; }
        public string TenDangNhap { get; set; }
        public string MatKhauMoi { get; set; }
        public string XacNhan { get; set; }
    }
}