using System;
using System.Data;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class BanThuocController : Controller
    {
        public ActionResult Index()
        {
            var page = new UiPageViewModel { Title = "Bán thuốc", Breadcrumb = "Quản lý bán hàng", Description = "Danh sách thuốc và số lượng tồn hiện tại.", SearchHint = "Tìm thuốc theo tên hoặc mã", EmptyMessage = "Chưa có thuốc trong danh mục." };
            try { page.Data = new SqlReadRepository().Query("SELECT TOP (100) MaThuoc, TenThuoc, HamLuong, DonViTinh, DonGiaBan, TrangThai FROM dbo.Thuoc ORDER BY TenThuoc"); }
            catch (Exception) { page.Data = new DataTable(); page.Description = "Không tải được danh mục thuốc."; }
            return View("~/Views/Shared/DataPage.cshtml", page);
        }
    }
}
