using System;
using System.Data;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class HoaDonController : Controller
    {
        public ActionResult Index()
        {
            var page = new UiPageViewModel { Title = "Hóa đơn", Breadcrumb = "Quản lý bán hàng", Description = "Hóa đơn đã lưu trong cơ sở dữ liệu.", EmptyMessage = "Chưa có hóa đơn." };
            try { page.Data = new SqlReadRepository().Query("SELECT TOP (100) h.MaHoaDon, h.NgayLap, k.TenKH AS KhachHang, n.HoTen AS NhanVien, h.TongTien, h.TrangThai FROM dbo.HoaDon h LEFT JOIN dbo.KhachHang k ON h.MaKH = k.MaKH LEFT JOIN dbo.NhanVien n ON h.MaNV = n.MaNV ORDER BY h.NgayLap DESC"); }
            catch (Exception) { page.Data = new DataTable(); page.Description = "Không tải được dữ liệu hóa đơn."; }
            return View("~/Views/Shared/DataPage.cshtml", page);
        }
    }
}
