using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DoAnPTTK_QuanLiNhaThuoc.Models
{
    public sealed class StoreCustomer
    {
        public string MaKH { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
    }

    public sealed class StoreProductListViewModel
    {
        public System.Data.DataTable Products { get; set; }
        public string Query { get; set; }
        public string Manufacturer { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string Sort { get; set; }
        public int Page { get; set; }
        public int PageCount { get; set; }
        public int Total { get; set; }
        public IList<string> Manufacturers { get; set; }
    }

    public sealed class StoreCartLine
    {
        public string MaThuoc { get; set; }
        public string TenThuoc { get; set; }
        public string HamLuong { get; set; }
        public string DonViTinh { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; }
        public int TonKhaDung { get; set; }
        public decimal ThanhTien { get { return DonGia * SoLuong; } }
    }

    public sealed class StoreCheckoutViewModel
    {
        [Required, StringLength(150)] public string TenNguoiNhan { get; set; }
        [Required, Phone, StringLength(20)] public string SoDienThoai { get; set; }
        [Required, StringLength(500)] public string DiaChi { get; set; }
        [StringLength(500)] public string GhiChu { get; set; }
        [Required] public string PhuongThucThanhToan { get; set; }
        public IList<StoreCartLine> Lines { get; set; }
        public decimal TongTien { get; set; }
    }

    public sealed class StoreRegisterViewModel
    {
        [Required, StringLength(150)] public string HoTen { get; set; }
        [Required, EmailAddress, StringLength(254)] public string Email { get; set; }
        [Required, Phone, StringLength(20)] public string SoDienThoai { get; set; }
        [Required, StringLength(100, MinimumLength = 4)] public string TenDangNhap { get; set; }
        [Required, StringLength(100, MinimumLength = 8), RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Mật khẩu cần có ít nhất một chữ cái và một chữ số.")] public string MatKhau { get; set; }
        [Required, Compare("MatKhau", ErrorMessage = "Mật khẩu xác nhận chưa khớp.")] public string XacNhanMatKhau { get; set; }
    }

    public sealed class StoreLoginViewModel
    {
        [Required(ErrorMessage = "Tên đăng nhập: không được để trống.")] public string TenDangNhap { get; set; }
        [Required(ErrorMessage = "Mật khẩu: không được để trống.")] public string MatKhau { get; set; }
        public string ReturnUrl { get; set; }
    }

    public sealed class StoreProfileViewModel
    {
        [Required, StringLength(150)] public string HoTen { get; set; }
        [Required, EmailAddress, StringLength(254)] public string Email { get; set; }
        [Required, Phone, StringLength(20)] public string SoDienThoai { get; set; }
        [StringLength(300)] public string DiaChi { get; set; }
    }

    public sealed class StorePasswordViewModel
    {
        [Required] public string MatKhauHienTai { get; set; }
        [Required, StringLength(100, MinimumLength = 8), RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Mật khẩu cần có ít nhất một chữ cái và một chữ số.")] public string MatKhauMoi { get; set; }
        [Required, Compare("MatKhauMoi", ErrorMessage = "Mật khẩu xác nhận chưa khớp.")] public string XacNhanMatKhau { get; set; }
    }

    public sealed class StorePrescriptionRequestViewModel
    {
        [Range(1, 99)] public int SoLuong { get; set; }
        [Required, StringLength(100)] public string SoDonThuoc { get; set; }
        [Required] public DateTime? NgayKeDon { get; set; }
        [Required, StringLength(150)] public string BacSiKeDon { get; set; }
        [StringLength(200)] public string CoSoKham { get; set; }
        [Required, StringLength(1000)] public string NoiDungBoSung { get; set; }
    }

    public sealed class StoreOrderListViewModel
    {
        public System.Data.DataTable Orders { get; set; }
    }
}
