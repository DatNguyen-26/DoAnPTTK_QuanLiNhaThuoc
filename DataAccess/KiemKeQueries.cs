using System;
using System.Data;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using static DoAnPTTK_QuanLiNhaThuoc.DataAccess.SqlHelper;

namespace DoAnPTTK_QuanLiNhaThuoc.DataAccess
{
    /// <summary>Đọc một phiếu kiểm kê kèm chi tiết; dùng chung cho màn Kiểm kê và Điều chỉnh tồn.</summary>
    public static class KiemKeQueries
    {
        public static KiemKeDetailsViewModel Load(SqlWriteRepository db, string id)
        {
            var h = db.Query(
                "SELECT k.MaPhieuKiemKe, k.NgayKiemKe, k.TrangThai, k.GhiChu, k.NgayGui, k.NgayDuyet, k.LyDoTraLai, k.DaDieuChinh, " +
                "v.HoTen AS NguoiLap, d.HoTen AS NguoiDuyet " +
                "FROM dbo.PhieuKiemKe k JOIN dbo.NhanVien v ON v.MaNV = k.MaNV LEFT JOIN dbo.NhanVien d ON d.MaNV = k.MaNVDuyet " +
                "WHERE k.MaPhieuKiemKe = @id", P("@id", SqlDbType.VarChar, 20, id ?? ""));
            if (h.Rows.Count == 0) return null;
            var r = h.Rows[0];

            var dong = db.Query(
                "SELECT c.MaCTKK, c.MaLo, l.SoLo, t.TenThuoc, t.DonViTinh, l.ViTriLuuTru, c.SoLuongHeThong, c.SoLuongThucTe, c.ChenhLech, " +
                "c.TinhTrang, c.NguyenNhanChenhLech, c.GhiChu, l.SoLuongTon AS TonHienTai " +
                "FROM dbo.ChiTietKiemKe c JOIN dbo.LoThuoc l ON l.MaLo = c.MaLo JOIN dbo.Thuoc t ON t.MaThuoc = l.MaThuoc " +
                "WHERE c.MaPhieuKiemKe = @id ORDER BY t.TenThuoc, l.HanSuDung, l.MaLo", P("@id", SqlDbType.VarChar, 20, id));

            var lech = false;
            foreach (DataRow x in dong.Rows)
                if (Convert.ToInt32(x["SoLuongHeThong"]) != Convert.ToInt32(x["TonHienTai"])) { lech = true; break; }

            return new KiemKeDetailsViewModel
            {
                MaPhieuKiemKe = Convert.ToString(r["MaPhieuKiemKe"]),
                NgayKiemKe = Convert.ToDateTime(r["NgayKiemKe"]),
                TrangThai = Convert.ToString(r["TrangThai"]),
                GhiChu = Convert.ToString(r["GhiChu"]),
                NguoiLap = Convert.ToString(r["NguoiLap"]),
                NguoiDuyet = Convert.ToString(r["NguoiDuyet"]),
                NgayGui = Dt(r["NgayGui"]),
                NgayDuyet = Dt(r["NgayDuyet"]),
                LyDoTraLai = Convert.ToString(r["LyDoTraLai"]),
                DaDieuChinh = Convert.ToBoolean(r["DaDieuChinh"]),
                Dong = dong,
                LechTon = lech
            };
        }

        private static DateTime? Dt(object o)
        {
            return o == null || o == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(o);
        }
    }
}