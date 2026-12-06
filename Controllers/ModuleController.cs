using System;
using System.Data;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class ModuleController : Controller
    {
        private readonly SqlReadRepository _db = new SqlReadRepository();

        public ActionResult Index(string id)
        {
            var key = (id ?? "").ToLowerInvariant();
            string title, sql;
            switch (key)
            {
                case "thuoc": title = "Quản lý thuốc"; sql = "SELECT MaThuoc, TenThuoc, HamLuong, DangBaoChe, DonViTinh, DonGiaBan, TrangThai FROM dbo.Thuoc ORDER BY TenThuoc"; break;
                case "lot": title = "Quản lý lô thuốc"; sql = "SELECT TOP (100) MaThuoc, TenThuoc, MaLo, SoLo, HanSuDung, SoLuongTon, ViTriLuuTru, TrangThai FROM dbo.v_TonKho ORDER BY HanSuDung"; break;
                case "nhacungcap": title = "Nhà cung cấp"; sql = "SELECT * FROM dbo.NhaCungCap"; break;
                case "nhapthuoc": title = "Nhập thuốc"; sql = "SELECT TOP (100) * FROM dbo.PhieuNhap ORDER BY NgayNhap DESC"; break;
                case "kiemke": title = "Kiểm kê kho"; sql = "SELECT TOP (100) * FROM dbo.PhieuKiemKe ORDER BY NgayKiemKe DESC"; break;
                case "dieuchinh": title = "Điều chỉnh tồn kho"; sql = "SELECT TOP (100) * FROM dbo.LichSuDieuChinhTonKho"; break;
                case "taikhoan": title = "Quản lý tài khoản"; sql = "SELECT MaTaiKhoan, TenDangNhap, MaNV, TrangThai FROM dbo.TaiKhoan"; break;
                default: return HttpNotFound();
            }

            try
            {
                return View("~/Views/Shared/DataPage.cshtml", new UiPageViewModel
                {
                    Title = title, Description = "Dữ liệu được đọc trực tiếp từ cơ sở dữ liệu hiện tại.",
                    Breadcrumb = "Quản lý kho", SearchHint = "Tìm trong danh sách...", Data = _db.Query(sql),
                    EmptyMessage = "Chưa có dữ liệu trong cơ sở dữ liệu."
                });
            }
            catch (Exception)
            {
                return View("~/Views/Shared/DataPage.cshtml", new UiPageViewModel { Title = title, Description = "Không tải được dữ liệu từ cơ sở dữ liệu.", Breadcrumb = "Quản lý kho", Data = new DataTable(), EmptyMessage = "Kiểm tra kết nối cơ sở dữ liệu rồi tải lại trang." });
            }
        }
    }
}
