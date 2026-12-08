using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class BanThuocController : Controller
    {
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string q)
        {
            var vm = new UiPageViewModel { Title = "Bán thuốc", Breadcrumb = "Quản lý bán hàng", Description = "Lập hóa đơn từ phiếu tiếp nhận. Database tự kiểm tra lô hợp lệ, đủ tồn và phân bổ FEFO.", EmptyMessage = "Không tìm thấy thuốc đang kinh doanh." };
            try { vm.Data = _read.Query("SELECT t.MaThuoc,t.TenThuoc,t.HamLuong,t.DonViTinh,t.DonGiaBan,SUM(CASE WHEN l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS DATE) THEN l.SoLuongTon ELSE 0 END) AS TonKhaDung FROM dbo.Thuoc t LEFT JOIN dbo.LoThuoc l ON l.MaThuoc=t.MaThuoc WHERE t.TrangThai=N'DangKinhDoanh' AND (@q=N'' OR t.MaThuoc LIKE @like OR t.TenThuoc LIKE @like) GROUP BY t.MaThuoc,t.TenThuoc,t.HamLuong,t.DonViTinh,t.DonGiaBan ORDER BY t.TenThuoc", new SqlParameter("@q", SqlDbType.NVarChar, 150) { Value = q ?? "" }, new SqlParameter("@like", SqlDbType.NVarChar, 160) { Value = "%" + (q ?? "") + "%" }); }
            catch (Exception) { vm.Data = new DataTable(); vm.Description = "Không tải được danh mục thuốc và tồn khả dụng."; }
            ViewBag.Query = q; return View(vm);
        }

        public ActionResult Create(string id)
        {
            try { var vm = LoadReceipt(id); if (vm != null) return View(vm); TempData["Err"] = "Phiếu không còn đủ điều kiện lập hóa đơn."; } catch (Exception) { TempData["Err"] = "Không tải được thông tin tồn kho. Hãy kiểm tra kết nối database."; } return RedirectToAction("Details", "TiepNhan", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(string id, string confirm)
        {
            try
            {
            var receipt = _read.Query("SELECT p.MaPhieuTiepNhan,p.TrangThai FROM dbo.PhieuTiepNhan p WHERE p.MaPhieuTiepNhan=@id AND p.TrangThai=N'DaXacNhan' AND NOT EXISTS(SELECT 1 FROM dbo.HoaDon h WHERE h.MaPhieuTiepNhan=p.MaPhieuTiepNhan)", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (receipt.Rows.Count == 0) { TempData["Err"] = "Phiếu không còn đủ điều kiện lập hóa đơn."; return RedirectToAction("Index", "TiepNhan"); }
            var user = CurrentUser.Get(HttpContext);
                if (user == null) throw new InvalidOperationException("Phiên đăng nhập đã hết hạn.");
                var invoice = _write.InTransaction((c, tx) =>
                {
                    string invoiceId;
                    using (var cmd = new SqlCommand("dbo.sp_LapHoaDon", c, tx) { CommandType = CommandType.StoredProcedure })
                    {
                        cmd.Parameters.Add("@MaPhieuTiepNhan", SqlDbType.VarChar, 20).Value = id;
                        cmd.Parameters.Add("@MaNV", SqlDbType.VarChar, 20).Value = user.MaNV;
                        var p = cmd.Parameters.Add("@MaHoaDon", SqlDbType.VarChar, 20); p.Direction = ParameterDirection.Output;
                        cmd.ExecuteNonQuery(); invoiceId = Convert.ToString(p.Value);
                    }
                    if (string.IsNullOrWhiteSpace(invoiceId)) throw new InvalidOperationException("Procedure không trả về mã hóa đơn.");
                    return invoiceId;
                });
                TempData["Ok"] = "Đã lập hóa đơn chờ thanh toán. Tồn kho chưa bị trừ."; return RedirectToAction("Details", "HoaDon", new { id = invoice });
            }
            catch (SqlException ex) { TempData["Err"] = ex.Number >= 50000 ? ex.Message : "Không lập được hóa đơn. Kiểm tra kết nối và dữ liệu."; return RedirectToAction("Details", "TiepNhan", new { id }); }
            catch (Exception) { TempData["Err"] = "Không lập được hóa đơn. Vui lòng thử lại hoặc đăng nhập lại."; return RedirectToAction("Details", "TiepNhan", new { id }); }
        }

        private TiepNhanFormViewModel LoadReceipt(string id)
        {
            var t = _read.Query("SELECT p.MaPhieuTiepNhan,p.TrangThai,p.MaKH,ISNULL(k.TenKH,N'Khách lẻ') TenKH,p.NoiDungYeuCau FROM dbo.PhieuTiepNhan p LEFT JOIN dbo.KhachHang k ON k.MaKH=p.MaKH WHERE p.MaPhieuTiepNhan=@id AND p.TrangThai=N'DaXacNhan' AND NOT EXISTS(SELECT 1 FROM dbo.HoaDon h WHERE h.MaPhieuTiepNhan=p.MaPhieuTiepNhan)", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (t.Rows.Count == 0) return null;
            var r = t.Rows[0]; var vm = new TiepNhanFormViewModel { MaPhieuTiepNhan = id, TenKH = Convert.ToString(r["TenKH"]), NoiDungYeuCau = Convert.ToString(r["NoiDungYeuCau"]) };
            vm.ChiTiet = new System.Collections.Generic.List<TiepNhanLineViewModel>();
            var lineTable = _read.Query("SELECT c.MaThuoc,c.SoLuongYeuCau,t.TenThuoc,t.HamLuong,t.DonViTinh,t.DonGiaBan,t.TrangThai ThuocTrangThai,ISNULL((SELECT SUM(l.SoLuongTon) FROM dbo.LoThuoc l WHERE l.MaThuoc=t.MaThuoc AND l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS DATE)),0) TonKhaDung,t.LaThuocKeDon FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaPhieuTiepNhan=@id ORDER BY t.TenThuoc", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            foreach (DataRow x in lineTable.Rows) vm.ChiTiet.Add(new TiepNhanLineViewModel { MaThuoc = Convert.ToString(x["MaThuoc"]), SoLuong = Convert.ToInt32(x["SoLuongYeuCau"]) });
            ViewBag.Products = lineTable;
            ViewBag.HasMissingPrescription = Convert.ToInt32(_read.Scalar("SELECT COUNT(*) FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaPhieuTiepNhan=@id AND t.LaThuocKeDon=1 AND NOT EXISTS(SELECT 1 FROM dbo.DonThuoc d JOIN dbo.ChiTietDonThuoc x ON x.MaDonThuoc=d.MaDonThuoc WHERE d.MaPhieuTiepNhan=c.MaPhieuTiepNhan AND x.MaThuoc=c.MaThuoc AND d.TrangThai=N'DaXacMinh' AND x.SoLuong>=c.SoLuongYeuCau)", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id })) > 0;
            return vm;
        }
    }
}
