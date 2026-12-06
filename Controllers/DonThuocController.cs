using System;
using System.Data;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class DonThuocController : Controller
    {
        public ActionResult Index()
        {
            var page = new UiPageViewModel { Title = "Đơn thuốc", Breadcrumb = "Quản lý bán hàng", Description = "Đơn thuốc được ghi nhận trong hệ thống.", EmptyMessage = "Chưa có đơn thuốc." };
            try { page.Data = new SqlReadRepository().Query("SELECT TOP (100) d.MaDonThuoc, d.NgayKeDon, k.TenKH AS KhachHang, d.BacSiKeDon FROM dbo.DonThuoc d LEFT JOIN dbo.PhieuTiepNhan p ON d.MaPhieuTiepNhan = p.MaPhieuTiepNhan LEFT JOIN dbo.KhachHang k ON p.MaKH = k.MaKH ORDER BY d.NgayKeDon DESC"); }
            catch (Exception) { page.Data = new DataTable(); page.Description = "Không tải được dữ liệu đơn thuốc. Có thể cần đối chiếu lại tên cột trong database."; }
            return View("~/Views/Shared/DataPage.cshtml", page);
        }
    }
}
