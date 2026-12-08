using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class HoaDonController : Controller
    {
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string q, string status)
        {
            var vm = new DoAnPTTK_QuanLiNhaThuoc.Models.UiPageViewModel { Title = "Hóa đơn", Breadcrumb = "Quản lý bán hàng", Description = "Theo dõi hóa đơn, chi tiết thuốc và trạng thái thanh toán.", EmptyMessage = "Chưa có hóa đơn phù hợp." };
            try { vm.Data = _read.Query("SELECT TOP(500) h.MaHoaDon,h.NgayLap,ISNULL(k.TenKH,N'Khách lẻ') KhachHang,n.HoTen NhanVien,h.TongTien,h.TrangThai,t.TrangThai TrangThaiThanhToan FROM dbo.HoaDon h LEFT JOIN dbo.KhachHang k ON k.MaKH=h.MaKH JOIN dbo.NhanVien n ON n.MaNV=h.MaNV OUTER APPLY (SELECT TOP(1) tt.TrangThai FROM dbo.ThanhToan tt WHERE tt.MaHoaDon=h.MaHoaDon ORDER BY CASE WHEN tt.TrangThai=N'ThanhCong' THEN 0 ELSE 1 END,tt.ThoiGian DESC,tt.MaThanhToan DESC) t WHERE (@q=N'' OR h.MaHoaDon LIKE @like OR k.TenKH LIKE @like OR n.HoTen LIKE @like) AND (@status=N'' OR h.TrangThai=@status) ORDER BY h.NgayLap DESC", new SqlParameter("@q", SqlDbType.NVarChar, 150) { Value = q ?? "" }, new SqlParameter("@like", SqlDbType.NVarChar, 160) { Value = "%" + (q ?? "") + "%" }, new SqlParameter("@status", SqlDbType.NVarChar, 30) { Value = status ?? "" }); }
            catch (Exception) { vm.Data = new DataTable(); vm.Description = "Không tải được danh sách hóa đơn."; }
            ViewBag.Query = q; ViewBag.Status = status; return View(vm);
        }

        public ActionResult Details(string id)
        {
            var h = _read.Query("SELECT h.*,ISNULL(k.TenKH,N'Khách lẻ') TenKhach,k.SoDienThoai,n.HoTen NhanVien,p.MaPhieuTiepNhan,p.TrangThai TrangThaiTiepNhan FROM dbo.HoaDon h LEFT JOIN dbo.KhachHang k ON k.MaKH=h.MaKH JOIN dbo.NhanVien n ON n.MaNV=h.MaNV LEFT JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=h.MaPhieuTiepNhan WHERE h.MaHoaDon=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (h.Rows.Count == 0) return HttpNotFound();
            ViewBag.Header = h.Rows[0]; ViewBag.Lines = _read.Query("SELECT c.SoLuong,c.DonGiaBan,c.ThanhTien,c.MaLo,l.SoLo,l.HanSuDung,t.MaThuoc,t.TenThuoc,t.HamLuong,t.DonViTinh FROM dbo.ChiTietHoaDon c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc JOIN dbo.LoThuoc l ON l.MaLo=c.MaLo AND l.MaThuoc=c.MaThuoc WHERE c.MaHoaDon=@id ORDER BY t.TenThuoc,l.HanSuDung", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.Payments = _read.Query("SELECT MaThanhToan,ThoiGian,PhuongThuc,SoTien,TrangThai FROM dbo.ThanhToan WHERE MaHoaDon=@id ORDER BY ThoiGian DESC", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Cancel(string id)
        {
            try
            {
                _write.InTransaction((c, tx) =>
                {
                    string receiptId;
                    using (var cmd = new SqlCommand("SELECT MaPhieuTiepNhan FROM dbo.HoaDon WITH(UPDLOCK,HOLDLOCK) WHERE MaHoaDon=@id AND TrangThai=N'ChoThanhToan'", c, tx)) { cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = id ?? ""; receiptId = cmd.ExecuteScalar() as string; }
                    if (receiptId == null) throw new InvalidOperationException("Chỉ có thể hủy hóa đơn đang chờ thanh toán.");
                    using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.ThanhToan WHERE MaHoaDon=@id AND TrangThai=N'ThanhCong'", c, tx)) { cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = id; if (Convert.ToInt32(cmd.ExecuteScalar()) != 0) throw new InvalidOperationException("Hóa đơn đã có thanh toán thành công."); }
                    using (var cmd = new SqlCommand("UPDATE dbo.HoaDon SET TrangThai=N'Huy' WHERE MaHoaDon=@id AND TrangThai=N'ChoThanhToan'; UPDATE dbo.PhieuTiepNhan SET TrangThai=N'DaHuy' WHERE MaPhieuTiepNhan=@receipt AND TrangThai=N'DaLapHoaDon'", c, tx)) { cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = id; cmd.Parameters.Add("@receipt", SqlDbType.VarChar, 20).Value = (object)receiptId ?? DBNull.Value; cmd.ExecuteNonQuery(); }
                    return 0;
                });
                TempData["Ok"] = "Đã hủy hóa đơn chờ thanh toán; tồn kho không thay đổi.";
            }
            catch (Exception ex) { TempData["Err"] = ex.Message; }
            return RedirectToAction("Details", new { id });
        }
    }
}
