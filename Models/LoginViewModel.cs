using System.ComponentModel.DataAnnotations;

namespace DoAnPTTK_QuanLiNhaThuoc.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập."), StringLength(100)]
        public string TenDangNhap { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), StringLength(200), DataType(DataType.Password)]
        public string MatKhau { get; set; }

        public string ReturnUrl { get; set; }
    }
}