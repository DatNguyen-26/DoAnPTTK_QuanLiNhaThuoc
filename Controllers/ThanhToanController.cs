using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class ThanhToanController : Controller
    {
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string q)
        {
            var vm = new UiPageViewModel { Title = "Thanh toán", Breadcrumb = "Quản lý bán hàng", Description = "Lịch sử giao dịch. Giao dịch thất bại không trừ kho; hóa đơn chờ thanh toán có thể thử lại.", EmptyMessage = "Chưa có giao dịch thanh toán." };
            try { vm.Data = _read.Query("SELECT TOP(500) t.MaThanhToan,t.ThoiGian,t.MaHoaDon,ISNULL(k.TenKH,N'Khách lẻ') KhachHang,t.PhuongThuc,t.SoTien,t.TrangThai,h.TrangThai TrangThaiHoaDon FROM dbo.ThanhToan t JOIN dbo.HoaDon h ON h.MaHoaDon=t.MaHoaDon LEFT JOIN dbo.KhachHang k ON k.MaKH=h.MaKH WHERE (@q=N'' OR t.MaThanhToan LIKE @like OR t.MaHoaDon LIKE @like OR k.TenKH LIKE @like) ORDER BY t.ThoiGian DESC", new SqlParameter("@q", SqlDbType.NVarChar, 150) { Value = q ?? "" }, new SqlParameter("@like", SqlDbType.NVarChar, 160) { Value = "%" + (q ?? "") + "%" }); }
            catch (Exception) { vm.Data = new DataTable(); vm.Description = "Không tải được lịch sử thanh toán."; }
            ViewBag.Query = q; return View(vm);
        }

        public ActionResult Create(string id)
        {
            var h = FindPendingInvoice(id);
            if (h == null) return new HttpStatusCodeResult(404, "Hóa đơn không tồn tại hoặc không chờ thanh toán.");
            ViewBag.Invoice = h;
            return View(new ThanhToanFormViewModel { MaHoaDon = id, SoTien = Convert.ToDecimal(h["TongTien"]), PhuongThuc = "TienMat" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(ThanhToanFormViewModel model)
        {
            if (model.PhuongThuc != "TienMat" && model.PhuongThuc != "ChuyenKhoan") ModelState.AddModelError("PhuongThuc", "Phương thức thanh toán không hợp lệ.");
            var h = FindPendingInvoice(model.MaHoaDon);
            if (h == null) return new HttpStatusCodeResult(409, "Hóa đơn không còn chờ thanh toán.");
            if (!ModelState.IsValid) { ViewBag.Invoice = h; return View(model); }
            var total = Convert.ToDecimal(h["TongTien"]);
            var attemptId = "TT" + Guid.NewGuid().ToString("N").Substring(0, 18);
            try
            {
                _write.InTransaction((c, tx) =>
                {
                    using (var cmd = new SqlCommand("dbo.sp_XacNhanThanhToan", c, tx) { CommandType = CommandType.StoredProcedure })
                    {
                        cmd.Parameters.Add("@MaHoaDon", SqlDbType.VarChar, 20).Value = model.MaHoaDon;
                        cmd.Parameters.Add("@MaThanhToan", SqlDbType.VarChar, 20).Value = attemptId;
                        cmd.Parameters.Add("@PhuongThuc", SqlDbType.NVarChar, 30).Value = model.PhuongThuc;
                        var amount = cmd.Parameters.Add("@SoTien", SqlDbType.Decimal); amount.Precision = 18; amount.Scale = 2; amount.Value = total;
                        cmd.Parameters.Add("@ThanhCong", SqlDbType.Bit).Value = model.ThanhCong;
                        cmd.ExecuteNonQuery();
                    }
                    return 0;
                });
                TempData[model.ThanhCong ? "Ok" : "Err"] = model.ThanhCong ? "Thanh toán thành công; hóa đơn xác nhận và tồn kho đã trừ trong cùng transaction." : "Đã ghi nhận thanh toán thất bại. Hóa đơn vẫn chờ thanh toán và tồn kho không thay đổi; có thể thử lại.";
                return RedirectToAction("Details", "HoaDon", new { id = model.MaHoaDon });
            }
            catch (Exception ex) { ModelState.AddModelError("", "Không ghi nhận được giao dịch: " + ex.Message); ViewBag.Invoice = h; return View(model); }
        }

        private DataRow FindPendingInvoice(string id)
        {
            var t = _read.Query("SELECT h.MaHoaDon,h.NgayLap,h.TongTien,h.TrangThai,ISNULL(k.TenKH,N'Khách lẻ') TenKhach FROM dbo.HoaDon h LEFT JOIN dbo.KhachHang k ON k.MaKH=h.MaKH WHERE h.MaHoaDon=@id AND h.TrangThai=N'ChoThanhToan'", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            return t.Rows.Count == 0 ? null : t.Rows[0];
        }
    }
}
