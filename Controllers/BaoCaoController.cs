using System;
using System.Data;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class BaoCaoController : Controller
    {
        [ActionName("ThongKe")]
        public ActionResult Statistics()
        {
            var page = new UiPageViewModel { Title = "Báo cáo doanh thu", Breadcrumb = "Thống kê", Description = "Tổng hợp doanh thu từ view v_DoanhThu trong database.", EmptyMessage = "Chưa có dữ liệu doanh thu." };
            try { page.Data = new SqlReadRepository().Query("SELECT Ngay, SoHoaDon, TongDoanhThu FROM dbo.v_DoanhThu ORDER BY Ngay DESC"); }
            catch (Exception) { page.Data = new DataTable(); page.Description = "Không tải được báo cáo doanh thu."; }
            return View("~/Views/Shared/DataPage.cshtml", page);
        }

        public ActionResult Index()
        {
            var db = new SqlReadRepository();
            var page = new UiPageViewModel { Title = "Báo cáo & thống kê", Breadcrumb = "Thống kê", Description = "Chỉ số tổng hợp trực tiếp từ database hiện tại.", EmptyMessage = "Chưa có dữ liệu báo cáo." };
            try
            {
                page.MetricLabels = new[] { "Doanh thu", "Hóa đơn", "Thuốc trong danh mục", "Khách hàng" };
                page.MetricValues = new[] { db.Scalar("SELECT ISNULL(SUM(TongTien), 0) FROM dbo.HoaDon WHERE TrangThai = N'DaThanhToan'"), db.Scalar("SELECT COUNT(*) FROM dbo.HoaDon"), db.Scalar("SELECT COUNT(*) FROM dbo.Thuoc"), db.Scalar("SELECT COUNT(*) FROM dbo.KhachHang") };
                page.Data = db.Query("SELECT TOP (8) h.MaHoaDon, h.NgayLap, k.TenKH AS KhachHang, h.TongTien, h.TrangThai FROM dbo.HoaDon h LEFT JOIN dbo.KhachHang k ON h.MaKH = k.MaKH ORDER BY h.NgayLap DESC");
                page.SecondaryData = db.Query("SELECT TOP (6) MaThuoc, TenThuoc, MaLo, SoLuongTon, HanSuDung, TrangThai FROM dbo.v_TonKho WHERE HanSuDung IS NOT NULL ORDER BY HanSuDung");
                page.ChartData = db.Query("SELECT Ngay, SoHoaDon, TongDoanhThu FROM (SELECT TOP (7) Ngay, SoHoaDon, TongDoanhThu FROM dbo.v_DoanhThu ORDER BY Ngay DESC) d ORDER BY Ngay");
            }
            catch (Exception) { page.MetricLabels = new string[0]; page.MetricValues = new object[0]; page.Data = new DataTable(); page.SecondaryData = new DataTable(); page.ChartData = new DataTable(); page.Description = "Không tải được báo cáo từ cơ sở dữ liệu."; }
            return View("~/Views/BaoCao/Index.cshtml", page);
        }
    }
}
