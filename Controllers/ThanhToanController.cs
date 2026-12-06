using System;
using System.Data;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class ThanhToanController : Controller
    {
        public ActionResult Index()
        {
            var page = new UiPageViewModel { Title = "Thanh toán", Breadcrumb = "Quản lý bán hàng", Description = "Trạng thái thanh toán theo các hóa đơn hiện có.", EmptyMessage = "Chưa có giao dịch thanh toán." };
            try { page.Data = new SqlReadRepository().Query("SELECT TOP (100) t.MaThanhToan, t.ThoiGian, t.PhuongThuc, t.SoTien, t.TrangThai, t.MaHoaDon FROM dbo.ThanhToan t ORDER BY t.ThoiGian DESC"); }
            catch (Exception) { page.Data = new DataTable(); page.Description = "Không tải được dữ liệu thanh toán."; }
            return View("~/Views/Shared/DataPage.cshtml", page);
        }
    }
}
