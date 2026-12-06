using System;
using System.Data;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class TiepNhanController : Controller
    {
        public ActionResult Index()
        {
            var page = new UiPageViewModel { Title = "Tiếp nhận khách hàng", Breadcrumb = "Quản lý bán hàng", Description = "Theo dõi các phiếu tiếp nhận đã ghi nhận.", EmptyMessage = "Chưa có phiếu tiếp nhận." };
            try { page.Data = new SqlReadRepository().Query("SELECT TOP (100) p.MaPhieuTiepNhan, p.NgayTiepNhan, k.TenKH AS KhachHang, p.NoiDungYeuCau, p.TrangThai, p.GhiChu FROM dbo.PhieuTiepNhan p LEFT JOIN dbo.KhachHang k ON p.MaKH = k.MaKH ORDER BY p.NgayTiepNhan DESC"); }
            catch (Exception) { page.Data = new DataTable(); page.Description = "Không tải được dữ liệu tiếp nhận từ cơ sở dữ liệu."; }
            return View("~/Views/Shared/DataPage.cshtml", page);
        }
    }
}
