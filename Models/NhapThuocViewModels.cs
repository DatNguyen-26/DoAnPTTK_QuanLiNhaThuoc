using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Web.Mvc;

namespace DoAnPTTK_QuanLiNhaThuoc.Models
{
    public class PhieuNhapCreateViewModel
    {
        [Required(ErrorMessage = "Vui lòng chọn nhà cung cấp.")]
        public string MaNCC { get; set; }

        [StringLength(100, ErrorMessage = "Số chứng từ tối đa 100 ký tự.")]
        public string SoChungTu { get; set; }

        [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
        public string GhiChu { get; set; }

        public IEnumerable<SelectListItem> DanhSachNCC { get; set; }
    }

    public class ChiTietNhapViewModel
    {
        public string MaPhieuNhap { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn thuốc.")]
        public string MaThuoc { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lô."), StringLength(50, ErrorMessage = "Số lô tối đa 50 ký tự.")]
        public string SoLo { get; set; }

        /// <summary>yyyy-MM-dd (input type=date). Chỉ bắt buộc khi là lô mới.</summary>
        public string HanSuDung { get; set; }

        [StringLength(100, ErrorMessage = "Vị trí tối đa 100 ký tự.")]
        public string ViTriLuuTru { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng."), Range(1, 1000000, ErrorMessage = "Số lượng phải từ 1 trở lên.")]
        public int? SoLuongNhap { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập đơn giá nhập."), Range(0, 1000000000, ErrorMessage = "Đơn giá không được âm.")]
        public decimal? DonGiaNhap { get; set; }
    }

    public class PhieuNhapDetailsViewModel
    {
        public string MaPhieuNhap { get; set; }
        public DateTime NgayNhap { get; set; }
        public string TenNCC { get; set; }
        public string NguoiLap { get; set; }
        public string SoChungTu { get; set; }
        public string GhiChu { get; set; }
        public string TrangThai { get; set; }
        public decimal TongTien { get; set; }
        public DataTable Dong { get; set; }
        public IEnumerable<SelectListItem> DanhSachThuoc { get; set; }
        public ChiTietNhapViewModel Form { get; set; }

        public bool DuocSua { get { return TrangThai == "ChoXacNhan"; } }
    }

    public static class PhieuNhapUi
    {
        public static string Nhan(string trangThai)
        {
            switch (trangThai)
            {
                case "ChoXacNhan": return "Chờ xác nhận";
                case "DaXacNhan": return "Đã xác nhận";
                case "Huy": return "Đã hủy";
                default: return trangThai;
            }
        }

        public static string Css(string trangThai)
        {
            switch (trangThai)
            {
                case "ChoXacNhan": return "kho-badge-wait";
                case "DaXacNhan": return "kho-badge-ok";
                default: return "kho-badge-off";
            }
        }
    }
}