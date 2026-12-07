using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    [AllowAnonymous]
    public class PrescriptionRequestController : Controller
    {
        private const int MaxFileBytes = 5 * 1024 * 1024;
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index()
        {
            var customer = Customer;
            if (customer == null) return RedirectToAction("Login", "StoreAccount", new { returnUrl = Url.Action("Index") });
            ViewBag.Customer = customer; ViewBag.Title = "Yêu cầu kiểm tra đơn thuốc";
            return View(_read.Query(
                "SELECT d.MaDonThuoc AS MaYeuCau,p.NgayTiepNhan AS NgayGui,d.TrangThai,d.SoDonThuoc,t.TenThuoc,c.SoLuong,d.LyDoXuLy " +
                "FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan JOIN dbo.ChiTietDonThuoc c ON c.MaDonThuoc=d.MaDonThuoc JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc " +
                "WHERE p.MaKH=@customer AND p.MaNV IS NULL ORDER BY p.NgayTiepNhan DESC",
                new SqlParameter("@customer", SqlDbType.VarChar, 20) { Value = customer.MaKH }));
        }

        public ActionResult Details(string id)
        {
            var customer = Customer;
            if (customer == null) return RedirectToAction("Login", "StoreAccount", new { returnUrl = Url.Action("Index") });
            var request = _read.Query(
                "SELECT d.MaDonThuoc AS MaYeuCau,c.MaThuoc,c.SoLuong,d.SoDonThuoc,d.NgayKeDon,d.BacSiKeDon,d.CoSoKham,d.GhiChu AS NoiDungBoSung,d.TenTep,d.TrangThai,d.LyDoXuLy,p.NgayTiepNhan AS NgayGui,t.TenThuoc,t.HamLuong " +
                "FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan JOIN dbo.ChiTietDonThuoc c ON c.MaDonThuoc=d.MaDonThuoc JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc " +
                "WHERE p.MaKH=@customer AND p.MaNV IS NULL AND d.MaDonThuoc=@id",
                new SqlParameter("@customer", SqlDbType.VarChar, 20) { Value = customer.MaKH }, new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (request.Rows.Count == 0) return HttpNotFound();
            ViewBag.History = _read.Query("SELECT d.TrangThai,p.NgayTiepNhan AS ThoiGian,COALESCE(d.LyDoXuLy,d.GhiChu) AS GhiChu FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan WHERE d.MaDonThuoc=@id",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.Customer = customer; ViewBag.Title = "Chi tiết yêu cầu đơn thuốc";
            return View(request.Rows[0]);
        }

        public ActionResult Create(string productId)
        {
            var customer = Customer;
            if (customer == null) return RedirectToAction("Login", "StoreAccount", new { returnUrl = Url.Action("Create", new { productId }) });
            var product = PrescriptionProduct(productId);
            if (product == null) return HttpNotFound();
            ViewBag.Product = product.Rows[0]; ViewBag.Customer = customer; ViewBag.Title = "Gửi đơn thuốc để dược sĩ kiểm tra";
            return View(new StorePrescriptionRequestViewModel { NgayKeDon = DateTime.Today, SoLuong = 1 });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(string productId, StorePrescriptionRequestViewModel model, HttpPostedFileBase prescription)
        {
            var customer = Customer;
            if (customer == null) return RedirectToAction("Login", "StoreAccount", new { returnUrl = Url.Action("Create", new { productId }) });
            var product = PrescriptionProduct(productId);
            if (product == null) return HttpNotFound();
            byte[] content; string mime; string name;
            if (!ReadPrescription(prescription, out content, out mime, out name)) ModelState.AddModelError("", "Tệp bắt buộc là PDF, JPEG hoặc PNG, tối đa 5 MB.");
            if (model.NgayKeDon.HasValue && model.NgayKeDon.Value.Date > DateTime.Today) ModelState.AddModelError("NgayKeDon", "Ngày kê đơn không thể ở tương lai.");
            if (!ModelState.IsValid) { ViewBag.Product = product.Rows[0]; ViewBag.Customer = customer; ViewBag.Title = "Gửi đơn thuốc để dược sĩ kiểm tra"; return View(model); }
            try
            {
                var receiptId = "TN" + Guid.NewGuid().ToString("N").Substring(0, 18).ToUpperInvariant();
                var prescriptionId = "DT" + Guid.NewGuid().ToString("N").Substring(0, 18).ToUpperInvariant();
                var lineId = "CT" + Guid.NewGuid().ToString("N").Substring(0, 18).ToUpperInvariant();
                _write.InTransaction((connection, tx) =>
                {
                    SqlHelper.Exec(connection, tx,
                        "INSERT dbo.PhieuTiepNhan(MaPhieuTiepNhan,NoiDungYeuCau,TrangThai,MaKH,MaNV,GhiChu) VALUES(@receipt,@content,N'DangTiepNhan',@customer,NULL,@notes); " +
                        "INSERT dbo.DonThuoc(MaDonThuoc,SoDonThuoc,NgayKeDon,BacSiKeDon,CoSoKham,MaPhieuTiepNhan,GhiChu,TepDonThuoc,TenTep,LoaiTep,TrangThai,NgayGui) " +
                        "SELECT @prescription,@number,@date,@doctor,@clinic,@receipt,@notes,@file,@filename,@mime,N'ChoXacMinh',SYSDATETIME() FROM dbo.Thuoc WHERE MaThuoc=@product AND TrangThai=N'DangKinhDoanh' AND LaThuocKeDon=1; " +
                        "IF @@ROWCOUNT=0 THROW 52101,N'Sản phẩm không còn được đánh dấu thuốc kê đơn.',1; " +
                        "INSERT dbo.ChiTietDonThuoc(MaCTDonThuoc,MaDonThuoc,MaThuoc,HamLuongKeDon,SoLuong,HuongDanSuDung) SELECT @line,@prescription,MaThuoc,HamLuong,@quantity,@notes FROM dbo.Thuoc WHERE MaThuoc=@product",
                        new SqlParameter("@receipt", SqlDbType.VarChar, 20) { Value = receiptId }, new SqlParameter("@prescription", SqlDbType.VarChar, 20) { Value = prescriptionId },
                        new SqlParameter("@line", SqlDbType.VarChar, 20) { Value = lineId }, new SqlParameter("@customer", SqlDbType.VarChar, 20) { Value = customer.MaKH },
                        new SqlParameter("@content", SqlDbType.NVarChar, 1000) { Value = "Khách gửi đơn thuốc để dược sĩ kiểm tra." },
                        new SqlParameter("@notes", SqlDbType.NVarChar, 1000) { Value = model.NoiDungBoSung.Trim() }, new SqlParameter("@product", SqlDbType.VarChar, 20) { Value = productId },
                        new SqlParameter("@number", SqlDbType.NVarChar, 100) { Value = model.SoDonThuoc.Trim() }, new SqlParameter("@date", SqlDbType.Date) { Value = model.NgayKeDon.Value.Date },
                        new SqlParameter("@doctor", SqlDbType.NVarChar, 150) { Value = model.BacSiKeDon.Trim() }, new SqlParameter("@clinic", SqlDbType.NVarChar, 200) { Value = (object)model.CoSoKham ?? DBNull.Value },
                        new SqlParameter("@file", SqlDbType.VarBinary, -1) { Value = content }, new SqlParameter("@filename", SqlDbType.NVarChar, 255) { Value = name },
                        new SqlParameter("@mime", SqlDbType.VarChar, 50) { Value = mime }, new SqlParameter("@quantity", SqlDbType.Int) { Value = model.SoLuong });
                    return true;
                });
                TempData["StoreSuccess"] = "Đã gửi yêu cầu. Dược sĩ sẽ kiểm tra tài liệu và cập nhật trạng thái.";
                return RedirectToAction("Details", new { id = prescriptionId });
            }
            catch (SqlException) { ModelState.AddModelError("", "Không gửi được yêu cầu. Vui lòng thử lại."); ViewBag.Product = product.Rows[0]; ViewBag.Customer = customer; ViewBag.Title = "Gửi đơn thuốc để dược sĩ kiểm tra"; return View(model); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Supplement(string id, string noiDungBoSung, HttpPostedFileBase prescription)
        {
            var customer = Customer;
            if (customer == null) return RedirectToAction("Login", "StoreAccount", new { returnUrl = Url.Action("Index") });
            if (string.IsNullOrWhiteSpace(noiDungBoSung) || noiDungBoSung.Trim().Length > 1000)
            { TempData["StoreError"] = "Vui lòng nhập thông tin bổ sung (tối đa 1000 ký tự)."; return RedirectToAction("Details", new { id }); }
            byte[] content = null; string mime = null; string name = null;
            if (prescription != null && prescription.ContentLength > 0 && !ReadPrescription(prescription, out content, out mime, out name))
            { TempData["StoreError"] = "Tệp đính kèm phải là PDF, JPEG hoặc PNG, tối đa 5 MB."; return RedirectToAction("Details", new { id }); }
            try
            {
                var changed = _write.Execute(
                    "UPDATE d SET GhiChu=@notes,TrangThai=N'ChoXacMinh',LyDoXuLy=NULL,MaNVXuLy=NULL,NgayXuLy=NULL,TepDonThuoc=COALESCE(@file,d.TepDonThuoc),TenTep=COALESCE(@filename,d.TenTep),LoaiTep=COALESCE(@mime,d.LoaiTep) " +
                    "FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan WHERE d.MaDonThuoc=@id AND p.MaKH=@customer AND d.TrangThai=N'CanBoSung';",
                    new SqlParameter("@notes", SqlDbType.NVarChar, 1000) { Value = noiDungBoSung.Trim() }, new SqlParameter("@file", SqlDbType.VarBinary, -1) { Value = (object)content ?? DBNull.Value },
                    new SqlParameter("@filename", SqlDbType.NVarChar, 255) { Value = (object)name ?? DBNull.Value }, new SqlParameter("@mime", SqlDbType.VarChar, 50) { Value = (object)mime ?? DBNull.Value },
                    new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" }, new SqlParameter("@customer", SqlDbType.VarChar, 20) { Value = customer.MaKH });
                TempData[changed == 0 ? "StoreError" : "StoreSuccess"] = changed == 0 ? "Yêu cầu này không chờ bổ sung." : "Đã gửi phần bổ sung để dược sĩ xem lại.";
            }
            catch (SqlException) { TempData["StoreError"] = "Không lưu được phần bổ sung."; }
            return RedirectToAction("Details", new { id });
        }

        private StoreCustomer Customer { get { return StoreAccountController.Get(HttpContext); } }
        private DataTable PrescriptionProduct(string id)
        {
            return _read.Query("SELECT MaThuoc,TenThuoc,HamLuong,DangBaoChe,DonViTinh FROM dbo.Thuoc WHERE MaThuoc=@id AND TrangThai=N'DangKinhDoanh' AND LaThuocKeDon=1",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
        }
        private static bool ReadPrescription(HttpPostedFileBase file, out byte[] bytes, out string mime, out string safeName)
        {
            bytes = null; mime = null; safeName = null;
            if (file == null || file.ContentLength <= 0 || file.ContentLength > MaxFileBytes) return false;
            using (var input = file.InputStream) using (var memory = new MemoryStream()) { input.CopyTo(memory); bytes = memory.ToArray(); }
            var pdf = bytes.Length >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D;
            var jpeg = bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            var png = bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;
            if (!pdf && !jpeg && !png) { bytes = null; return false; }
            mime = pdf ? "application/pdf" : jpeg ? "image/jpeg" : "image/png";
            safeName = Path.GetFileName(file.FileName ?? "don-thuoc"); if (safeName.Length > 255) safeName = safeName.Substring(safeName.Length - 255);
            return true;
        }
    }
}
