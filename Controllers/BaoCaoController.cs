using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class BaoCaoController : Controller
    {
        private readonly SqlReadRepository _db = new SqlReadRepository();

        [ActionName("ThongKe")]
        public ActionResult Statistics(DateTime? from, DateTime? to)
        {
            var today = DateTime.Today;
            var start = (from ?? new DateTime(today.Year, today.Month, 1)).Date;
            var end = (to ?? today).Date;
            if (start > end)
            {
                ModelState.AddModelError("", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
                end = start;
            }
            var vm = new BaoCaoViewModel { TuNgay = start, DenNgay = end, DoanhThuTheoNgay = new DataTable(), ThuocBan = new DataTable(), ThuocTon = new DataTable() };
            try
            {
                vm.DoanhThu = Convert.ToDecimal(_db.Scalar("SELECT ISNULL(SUM(t.SoTien),0) FROM dbo.ThanhToan t JOIN dbo.HoaDon h ON h.MaHoaDon=t.MaHoaDon WHERE t.TrangThai=N'ThanhCong' AND h.TrangThai=N'DaThanhToan' AND t.ThoiGian>=@from AND t.ThoiGian<@to", Parameters(start, end)));
                vm.SoHoaDon = Convert.ToInt32(_db.Scalar("SELECT COUNT(DISTINCT h.MaHoaDon) FROM dbo.ThanhToan t JOIN dbo.HoaDon h ON h.MaHoaDon=t.MaHoaDon WHERE t.TrangThai=N'ThanhCong' AND h.TrangThai=N'DaThanhToan' AND t.ThoiGian>=@from AND t.ThoiGian<@to", Parameters(start, end)));
                vm.TienNhap = Convert.ToDecimal(_db.Scalar("SELECT ISNULL(SUM(c.ThanhTien),0) FROM dbo.PhieuNhap p JOIN dbo.ChiTietPhieuNhap c ON c.MaPhieuNhap=p.MaPhieuNhap WHERE p.TrangThai=N'DaXacNhan' AND p.NgayNhap>=@from AND p.NgayNhap<@to", Parameters(start, end)));
                vm.SoThuocTon = Convert.ToInt32(_db.Scalar("SELECT COUNT(DISTINCT MaThuoc) FROM dbo.v_TonKho WHERE SoLuongTon>0"));
                vm.SoLuongTon = Convert.ToInt32(_db.Scalar("SELECT ISNULL(SUM(SoLuongTon),0) FROM dbo.v_TonKho"));
                vm.DoanhThuTheoNgay = _db.Query("SELECT CAST(t.ThoiGian AS date) Ngay,COUNT(DISTINCT h.MaHoaDon) SoHoaDon,SUM(t.SoTien) TongDoanhThu FROM dbo.ThanhToan t JOIN dbo.HoaDon h ON h.MaHoaDon=t.MaHoaDon WHERE t.TrangThai=N'ThanhCong' AND h.TrangThai=N'DaThanhToan' AND t.ThoiGian>=@from AND t.ThoiGian<@to GROUP BY CAST(t.ThoiGian AS date) ORDER BY Ngay", Parameters(start, end));
                vm.ThuocBan = _db.Query("SELECT TOP(100) x.MaThuoc,t.TenThuoc,SUM(x.SoLuong) SoLuongBan,SUM(x.ThanhTien) DoanhThu FROM dbo.ThanhToan tt JOIN dbo.HoaDon h ON h.MaHoaDon=tt.MaHoaDon JOIN dbo.ChiTietHoaDon x ON x.MaHoaDon=h.MaHoaDon JOIN dbo.Thuoc t ON t.MaThuoc=x.MaThuoc WHERE tt.TrangThai=N'ThanhCong' AND h.TrangThai=N'DaThanhToan' AND tt.ThoiGian>=@from AND tt.ThoiGian<@to GROUP BY x.MaThuoc,t.TenThuoc ORDER BY SUM(x.SoLuong) DESC,t.TenThuoc", Parameters(start, end));
                vm.ThuocTon = _db.Query("SELECT TOP(100) MaThuoc,TenThuoc,MaLo,SoLuongTon,HanSuDung,TrangThai FROM dbo.v_TonKho WHERE SoLuongTon>0 ORDER BY HanSuDung,TenThuoc");
            }
            catch (Exception) { ViewBag.DbError = "Không truy vấn được báo cáo. Kiểm tra database và các bảng ThanhToan, PhieuNhap, v_TonKho."; vm.DoanhThuTheoNgay = new DataTable(); vm.ThuocBan = new DataTable(); vm.ThuocTon = new DataTable(); }
            return View("ThongKe", vm);
        }

        private static SqlParameter[] Parameters(DateTime start, DateTime end)
        { return new[] { new SqlParameter("@from", SqlDbType.Date) { Value = start }, new SqlParameter("@to", SqlDbType.Date) { Value = end.AddDays(1) } }; }

        public ActionResult Index()
        {
            var vm = new UiPageViewModel { Title = "Tổng quan", Breadcrumb = "Tổng quan", Description = "Chỉ số vận hành lấy từ database.", EmptyMessage = "Chưa có dữ liệu." };
            try
            {
                vm.MetricLabels = new[] { "Doanh thu đã thu", "Hóa đơn đã thanh toán", "Thuốc còn tồn", "Khách hàng", "Thuốc tồn thấp", "Lô sắp hết hạn", "Đơn online chờ xác nhận" };
                vm.MetricValues = new object[] {
                    _db.Scalar("SELECT ISNULL(SUM(t.SoTien),0) FROM dbo.ThanhToan t JOIN dbo.HoaDon h ON h.MaHoaDon=t.MaHoaDon WHERE t.TrangThai=N'ThanhCong' AND h.TrangThai=N'DaThanhToan'"),
                    _db.Scalar("SELECT COUNT(*) FROM dbo.HoaDon WHERE TrangThai=N'DaThanhToan'"),
                    _db.Scalar("SELECT COUNT(DISTINCT MaThuoc) FROM dbo.v_TonKho WHERE SoLuongTon>0"),
                    _db.Scalar("SELECT COUNT(*) FROM dbo.KhachHang"),
                    _db.Scalar("SELECT COUNT(*) FROM (SELECT t.MaThuoc FROM dbo.Thuoc t LEFT JOIN dbo.LoThuoc l ON l.MaThuoc=t.MaThuoc AND l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS date) WHERE t.TrangThai=N'DangKinhDoanh' GROUP BY t.MaThuoc HAVING ISNULL(SUM(l.SoLuongTon),0) BETWEEN 0 AND 10) x"),
                    _db.Scalar("SELECT COUNT(*) FROM dbo.LoThuoc WHERE SoLuongTon>0 AND TrangThai=N'DangBan' AND HanSuDung>CAST(GETDATE() AS date) AND HanSuDung<=DATEADD(DAY,90,CAST(GETDATE() AS date))"),
                    _db.Scalar("SELECT COUNT(*) FROM dbo.PhieuTiepNhan p WHERE p.TrangThai=N'ChoXacNhan' AND p.LaDonTrucTuyen=1") };
                vm.Data = _db.Query("SELECT TOP(8) h.MaHoaDon,h.NgayLap,ISNULL(k.TenKH,N'Khách lẻ') KhachHang,t.SoTien,h.TrangThai FROM dbo.HoaDon h LEFT JOIN dbo.KhachHang k ON k.MaKH=h.MaKH JOIN dbo.ThanhToan t ON t.MaHoaDon=h.MaHoaDon WHERE t.TrangThai=N'ThanhCong' AND h.TrangThai=N'DaThanhToan' ORDER BY t.ThoiGian DESC");
                vm.SecondaryData = _db.Query("SELECT TOP(6) MaThuoc,TenThuoc,MaLo,SoLuongTon,HanSuDung,TrangThai FROM dbo.v_TonKho WHERE HanSuDung IS NOT NULL AND SoLuongTon>0 ORDER BY HanSuDung");
                vm.ChartData = _db.Query("SELECT CAST(t.ThoiGian AS date) Ngay,COUNT(DISTINCT h.MaHoaDon) SoHoaDon,SUM(t.SoTien) TongDoanhThu FROM dbo.ThanhToan t JOIN dbo.HoaDon h ON h.MaHoaDon=t.MaHoaDon WHERE t.TrangThai=N'ThanhCong' AND h.TrangThai=N'DaThanhToan' AND t.ThoiGian>=DATEADD(DAY,-6,CAST(GETDATE() AS date)) GROUP BY CAST(t.ThoiGian AS date) ORDER BY Ngay");
            }
            catch (Exception) { vm.MetricLabels = new string[0]; vm.MetricValues = new object[0]; vm.Data = new DataTable(); vm.SecondaryData = new DataTable(); vm.ChartData = new DataTable(); vm.Description = "Không tải được tổng quan. Kiểm tra kết nối database."; }
            return View("~/Views/BaoCao/Index.cshtml", vm);
        }
    }
}
