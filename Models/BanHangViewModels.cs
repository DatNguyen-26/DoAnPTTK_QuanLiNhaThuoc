using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DoAnPTTK_QuanLiNhaThuoc.Models
{
    public class KhachHangFormViewModel
    {
        public string MaKH { get; set; }
        [Required, StringLength(150)] public string TenKH { get; set; }
        [RegularExpression(@"^$|^[0-9+(). -]{8,20}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
        public string SoDienThoai { get; set; }
        [StringLength(300)] public string DiaChi { get; set; }
    }

    public class TiepNhanLineViewModel
    {
        [Required] public string MaThuoc { get; set; }
        [Range(1, 100000)] public int SoLuong { get; set; }
        [StringLength(300)] public string GhiChu { get; set; }
    }

    public class TiepNhanFormViewModel
    {
        public string MaPhieuTiepNhan { get; set; }
        public string MaKH { get; set; }
        public string TenKH { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
        [Required, StringLength(1000)] public string NoiDungYeuCau { get; set; }
        public List<TiepNhanLineViewModel> ChiTiet { get; set; } = new List<TiepNhanLineViewModel>();
        public List<KeyValuePair<string, string>> KhachHangOptions { get; set; } = new List<KeyValuePair<string, string>>();
        public List<KeyValuePair<string, string>> ThuocOptions { get; set; } = new List<KeyValuePair<string, string>>();
    }

    public class DonThuocFormViewModel
    {
        public string MaPhieuTiepNhan { get; set; }
        public string MaDonThuoc { get; set; }
        public string SoDonThuoc { get; set; }
        public DateTime? NgayKeDon { get; set; }
        public string BacSiKeDon { get; set; }
        public string CoSoKham { get; set; }
        public string GhiChu { get; set; }
        public List<DonThuocLineViewModel> ChiTiet { get; set; } = new List<DonThuocLineViewModel>();
        public List<KeyValuePair<string, string>> ThuocOptions { get; set; } = new List<KeyValuePair<string, string>>();
    }

    public class DonThuocLineViewModel
    {
        public string MaThuoc { get; set; }
        public string HamLuongKeDon { get; set; }
        public int SoLuong { get; set; }
        public string LieuDung { get; set; }
        public string TanSuat { get; set; }
        public string ThoiGianDung { get; set; }
        public string HuongDanSuDung { get; set; }
    }

    public class ThanhToanFormViewModel
    {
        [Required] public string MaHoaDon { get; set; }
        [Required] public string PhuongThuc { get; set; }
        public bool ThanhCong { get; set; }
        public decimal SoTien { get; set; }
    }

    public class BaoCaoViewModel
    {
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public decimal DoanhThu { get; set; }
        public int SoHoaDon { get; set; }
        public int SoThuocTon { get; set; }
        public int SoLuongTon { get; set; }
        public decimal TienNhap { get; set; }
        public System.Data.DataTable DoanhThuTheoNgay { get; set; }
        public System.Data.DataTable ThuocBan { get; set; }
        public System.Data.DataTable ThuocTon { get; set; }
    }
}
