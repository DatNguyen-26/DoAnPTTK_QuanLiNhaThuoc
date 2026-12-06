using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class KhachHangController : Controller
    {
        private readonly SqlReadRepository _db = new SqlReadRepository();
        public ActionResult Index(string q)
        {
            var page = new UiPageViewModel { Title = "Khách hàng", Breadcrumb = "Quản lý bán hàng", Description = "Danh sách khách hàng từ cơ sở dữ liệu.", SearchHint = "Tên, mã hoặc số điện thoại", EmptyMessage = "Chưa có khách hàng phù hợp." };
            try { page.Data = _db.Query("SELECT MaKH, TenKH, SoDienThoai, DiaChi FROM dbo.KhachHang WHERE (@q = N'' OR MaKH LIKE @like OR TenKH LIKE @like OR SoDienThoai LIKE @like) ORDER BY TenKH", new SqlParameter("@q", q ?? ""), new SqlParameter("@like", "%" + (q ?? "") + "%")); }
            catch (Exception) { page.Data = new DataTable(); page.Description = "Không tải được dữ liệu khách hàng. Kiểm tra kết nối cơ sở dữ liệu."; }
            return View("~/Views/Shared/DataPage.cshtml", page);
        }
    }
}
