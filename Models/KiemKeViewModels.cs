using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace DoAnPTTK_QuanLiNhaThuoc.Models
{
    public class KiemKeCreateViewModel
    {
        [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
        public string GhiChu { get; set; }
    }

    public class KiemKeLineInput
    {
        public string MaCTKK { get; set; }
        public int? SoLuongThucTe { get; set; }
        public string TinhTrang { get; set; }
        public string NguyenNhanChenhLech { get; set; }
        public string GhiChu { get; set; }
    }

    public class KiemKeSaveViewModel
    {
        public string MaPhieuKiemKe { get; set; }
        public List<KiemKeLineInput> Lines { get; set; }
    }

    public class KiemKeDetailsViewModel
    {
        public string MaPhieuKiemKe { get; set; }
        public DateTime NgayKiemKe { get; set; }
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }
        public string NguoiLap { get; set; }
        public string NguoiDuyet { get; set; }
        public DateTime? NgayGui { get; set; }
        public DateTime? NgayDuyet { get; set; }
        public string LyDoTraLai { get; set; }
        public bool DaDieuChinh { get; set; }
        public DataTable Dong { get; set; }

        /// <summary>Có lô nào mà tồn hiện tại khác tồn hệ thống ghi trên phiếu không.</summary>
        public bool LechTon { get; set; }
        public bool CoQuyenDuyet { get; set; }
        /// <summary>Giá trị người dùng vừa nhập (khi hiện lại form sau lỗi), khóa theo MaCTKK.</summary>
        public Dictionary<string, KiemKeLineInput> Nhap { get; set; }

        public bool DuocSua
        {
            get { return !DaDieuChinh && (TrangThai == "Nhap" || TrangThai == "YeuCauKiemTraLai"); }
        }
    }

    public static class KiemKeUi
    {
        public static readonly KeyValuePair<string, string>[] TinhTrang =
        {
            new KeyValuePair<string, string>("Tot", "Tốt"),
            new KeyValuePair<string, string>("HuHong", "Hư hỏng"),
            new KeyValuePair<string, string>("HetHan", "Hết hạn")
        };

        public static bool TinhTrangHopLe(string v)
        {
            foreach (var kv in TinhTrang) if (kv.Key == v) return true;
            return false;
        }

        public static string TinhTrangNhan(string v)
        {
            foreach (var kv in TinhTrang) if (kv.Key == v) return kv.Value;
            return v;
        }

        public static string Nhan(string trangThai)
        {
            switch (trangThai)
            {
                case "Nhap": return "Nháp";
                case "ChoDuyet": return "Chờ duyệt";
                case "DaDuyet": return "Đã duyệt";
                case "YeuCauKiemTraLai": return "Yêu cầu kiểm tra lại";
                default: return trangThai;
            }
        }

        public static string Css(string trangThai)
        {
            switch (trangThai)
            {
                case "DaDuyet": return "kho-badge-ok";
                case "ChoDuyet": return "kho-badge-wait";
                case "YeuCauKiemTraLai": return "kho-badge-err";
                default: return "kho-badge-off";
            }
        }
    }
}