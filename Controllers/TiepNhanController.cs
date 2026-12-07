using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class TiepNhanController : Controller
    {
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string q)
        {
            var vm = new UiPageViewModel { Title = "Tiếp nhận khách hàng", Breadcrumb = "Quản lý bán hàng", Description = "Phiếu tiếp nhận và tình trạng chuyển sang bán thuốc.", SearchHint = "Mã phiếu, tên khách hàng", EmptyMessage = "Chưa có phiếu tiếp nhận." };
            try { vm.Data = _read.Query("SELECT TOP(300) p.MaPhieuTiepNhan,p.NgayTiepNhan,ISNULL(k.TenKH,N'Khách lẻ') KhachHang,p.NoiDungYeuCau,p.TrangThai FROM dbo.PhieuTiepNhan p LEFT JOIN dbo.KhachHang k ON k.MaKH=p.MaKH WHERE (@q=N'' OR p.MaPhieuTiepNhan LIKE @like OR k.TenKH LIKE @like) ORDER BY p.NgayTiepNhan DESC", new SqlParameter("@q", SqlDbType.NVarChar, 150) { Value = q ?? "" }, new SqlParameter("@like", SqlDbType.NVarChar, 160) { Value = "%" + (q ?? "") + "%" }); }
            catch (Exception) { vm.Data = new DataTable(); vm.Description = "Không tải được phiếu tiếp nhận."; }
            ViewBag.Query = q;
            return View(vm);
        }

        public ActionResult Create() { return View("Form", Populate(new TiepNhanFormViewModel { ChiTiet = { new TiepNhanLineViewModel() } })); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(TiepNhanFormViewModel model)
        {
            CleanAndValidate(model);
            if (!ModelState.IsValid) return View("Form", Populate(model));
            try
            {
                var user = CurrentUser.Get(HttpContext);
                var id = _write.InTransaction((c, tx) =>
                {
                    if (user == null || !StaffIsActive(c, tx, user.MaNV)) throw new InvalidOperationException("Tài khoản nhân viên không còn hoạt động.");
                    var customerId = model.MaKH;
                    if (string.IsNullOrWhiteSpace(customerId) && !string.IsNullOrWhiteSpace(model.TenKH))
                    {
                        if (!string.IsNullOrWhiteSpace(model.SoDienThoai))
                        {
                            using (var phone = new SqlCommand("SELECT COUNT(*) FROM dbo.KhachHang WITH(UPDLOCK,HOLDLOCK) WHERE SoDienThoai=@phone", c, tx))
                            { phone.Parameters.Add("@phone", SqlDbType.VarChar, 20).Value = model.SoDienThoai.Trim(); if (Convert.ToInt32(phone.ExecuteScalar()) > 0) throw new InvalidOperationException("Số điện thoại đã thuộc khách hàng khác; hãy chọn khách hàng đó."); }
                        }
                        customerId = SqlWriteRepository.NextCode(c, tx, "KhachHang", "MaKH", "KH");
                        using (var cmd = new SqlCommand("INSERT dbo.KhachHang(MaKH,TenKH,SoDienThoai,DiaChi) VALUES(@id,@name,@phone,@address)", c, tx))
                        {
                            cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = customerId;
                            cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = model.TenKH.Trim();
                            cmd.Parameters.Add("@phone", SqlDbType.VarChar, 20).Value = DbValue(model.SoDienThoai);
                            cmd.Parameters.Add("@address", SqlDbType.NVarChar, 300).Value = DbValue(model.DiaChi);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    var receiptId = SqlWriteRepository.NextCode(c, tx, "PhieuTiepNhan", "MaPhieuTiepNhan", "TN");
                    using (var cmd = new SqlCommand("dbo.sp_TiepNhanKhachHang", c, tx) { CommandType = CommandType.StoredProcedure })
                    {
                        cmd.Parameters.Add("@MaPhieuTiepNhan", SqlDbType.VarChar, 20).Value = receiptId;
                        cmd.Parameters.Add("@MaKH", SqlDbType.VarChar, 20).Value = (object)customerId ?? DBNull.Value;
                        cmd.Parameters.Add("@MaNV", SqlDbType.VarChar, 20).Value = user.MaNV;
                        cmd.Parameters.Add("@NoiDungYeuCau", SqlDbType.NVarChar, 1000).Value = DbValue(model.NoiDungYeuCau);
                        var table = new DataTable(); table.Columns.Add("MaThuoc", typeof(string)); table.Columns.Add("SoLuongYeuCau", typeof(int)); table.Columns.Add("GhiChu", typeof(string));
                        foreach (var line in model.ChiTiet) table.Rows.Add(line.MaThuoc, line.SoLuong, DbValue(line.GhiChu));
                        var p = cmd.Parameters.AddWithValue("@ChiTiet", table); p.SqlDbType = SqlDbType.Structured; p.TypeName = "dbo.TVP_ChiTietTiepNhan";
                        cmd.ExecuteNonQuery();
                    }
                    return receiptId;
                });
                TempData["Ok"] = "Đã tạo phiếu tiếp nhận " + id + ".";
                return RedirectToAction("Details", new { id });
            }
            catch (Exception ex) { ModelState.AddModelError("", "Không tạo được phiếu tiếp nhận: " + SafeMessage(ex)); }
            return View("Form", Populate(model));
        }

        public ActionResult Details(string id)
        {
            var header = _read.Query("SELECT p.*,ISNULL(k.TenKH,N'Khách lẻ') TenKhach, k.SoDienThoai FROM dbo.PhieuTiepNhan p LEFT JOIN dbo.KhachHang k ON k.MaKH=p.MaKH WHERE p.MaPhieuTiepNhan=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (header.Rows.Count == 0) return HttpNotFound();
            ViewBag.Header = header.Rows[0];
            ViewBag.Lines = _read.Query("SELECT c.MaThuoc,t.TenThuoc,t.HamLuong,c.SoLuongYeuCau,c.GhiChu FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaPhieuTiepNhan=@id ORDER BY t.TenThuoc", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.Prescription = _read.Query("SELECT d.MaDonThuoc,d.SoDonThuoc,d.NgayKeDon,d.BacSiKeDon,d.CoSoKham FROM dbo.DonThuoc d WHERE d.MaPhieuTiepNhan=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.Invoice = _read.Query("SELECT MaHoaDon FROM dbo.HoaDon WHERE MaPhieuTiepNhan=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            return View();
        }

        public ActionResult Edit(string id)
        {
            var t = _read.Query("SELECT p.MaPhieuTiepNhan,p.MaKH,p.NoiDungYeuCau,p.TrangThai,(SELECT COUNT(*) FROM dbo.HoaDon h WHERE h.MaPhieuTiepNhan=p.MaPhieuTiepNhan) HasInvoice FROM dbo.PhieuTiepNhan p WHERE p.MaPhieuTiepNhan=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (t.Rows.Count == 0) return HttpNotFound();
            var r = t.Rows[0];
            if (Convert.ToString(r["TrangThai"]) != "DaXacNhan" || Convert.ToInt32(r["HasInvoice"]) > 0) return new HttpStatusCodeResult(409, "Phiếu đã chuyển sang bán thuốc, không thể sửa.");
            var model = new TiepNhanFormViewModel { MaPhieuTiepNhan = id, MaKH = r["MaKH"] == DBNull.Value ? "" : Convert.ToString(r["MaKH"]), NoiDungYeuCau = r["NoiDungYeuCau"] == DBNull.Value ? "" : Convert.ToString(r["NoiDungYeuCau"]) };
            var lines = _read.Query("SELECT MaThuoc,SoLuongYeuCau,GhiChu FROM dbo.ChiTietPhieuTiepNhan WHERE MaPhieuTiepNhan=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            foreach (DataRow line in lines.Rows) model.ChiTiet.Add(new TiepNhanLineViewModel { MaThuoc = Convert.ToString(line["MaThuoc"]), SoLuong = Convert.ToInt32(line["SoLuongYeuCau"]), GhiChu = line["GhiChu"] == DBNull.Value ? "" : Convert.ToString(line["GhiChu"]) });
            return View("Form", Populate(model));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(TiepNhanFormViewModel model)
        {
            CleanAndValidate(model);
            if (!ModelState.IsValid) return View("Form", Populate(model));
            try
            {
                _write.InTransaction((c, tx) =>
                {
                    using (var guard = new SqlCommand("SELECT TrangThai FROM dbo.PhieuTiepNhan WITH(UPDLOCK,HOLDLOCK) WHERE MaPhieuTiepNhan=@id", c, tx))
                    {
                        guard.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = model.MaPhieuTiepNhan;
                        if (!Equals(guard.ExecuteScalar(), "DaXacNhan")) throw new InvalidOperationException("Phiếu không còn ở trạng thái được sửa.");
                    }
                    using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.HoaDon WHERE MaPhieuTiepNhan=@id", c, tx)) { check.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = model.MaPhieuTiepNhan; if (Convert.ToInt32(check.ExecuteScalar()) > 0) throw new InvalidOperationException("Phiếu đã được lập hóa đơn."); }
                    using (var cmd = new SqlCommand("UPDATE dbo.PhieuTiepNhan SET MaKH=@kh,NoiDungYeuCau=@note WHERE MaPhieuTiepNhan=@id; DELETE dbo.ChiTietPhieuTiepNhan WHERE MaPhieuTiepNhan=@id;", c, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = model.MaPhieuTiepNhan; cmd.Parameters.Add("@kh", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(model.MaKH) ? (object)DBNull.Value : model.MaKH;
                        cmd.Parameters.Add("@note", SqlDbType.NVarChar, 1000).Value = DbValue(model.NoiDungYeuCau); cmd.ExecuteNonQuery();
                    }
                    foreach (var line in model.ChiTiet)
                    {
                        using (var cmd = new SqlCommand("INSERT dbo.ChiTietPhieuTiepNhan(MaCTTiepNhan,MaPhieuTiepNhan,MaThuoc,SoLuongYeuCau,GhiChu) VALUES(@line,@id,@drug,@qty,@note)", c, tx))
                        {
                            cmd.Parameters.Add("@line", SqlDbType.VarChar, 20).Value = "TNCT" + Guid.NewGuid().ToString("N").Substring(0, 16); cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = model.MaPhieuTiepNhan;
                            cmd.Parameters.Add("@drug", SqlDbType.VarChar, 20).Value = line.MaThuoc; cmd.Parameters.Add("@qty", SqlDbType.Int).Value = line.SoLuong; cmd.Parameters.Add("@note", SqlDbType.NVarChar, 300).Value = DbValue(line.GhiChu); cmd.ExecuteNonQuery();
                        }
                    }
                    return 0;
                });
                TempData["Ok"] = "Đã cập nhật phiếu tiếp nhận."; return RedirectToAction("Details", new { id = model.MaPhieuTiepNhan });
            }
            catch (Exception ex) { ModelState.AddModelError("", "Không cập nhật được phiếu: " + SafeMessage(ex)); }
            return View("Form", Populate(model));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Cancel(string id)
        {
            try
            {
                var changed = _write.Execute("UPDATE p SET TrangThai=N'DaHuy' FROM dbo.PhieuTiepNhan p WHERE p.MaPhieuTiepNhan=@id AND p.TrangThai=N'DaXacNhan' AND NOT EXISTS(SELECT 1 FROM dbo.HoaDon h WHERE h.MaPhieuTiepNhan=p.MaPhieuTiepNhan)", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
                TempData[changed == 1 ? "Ok" : "Err"] = changed == 1 ? "Đã hủy phiếu tiếp nhận." : "Phiếu đã chuyển trạng thái hoặc đã lập hóa đơn nên không thể hủy.";
            }
            catch (Exception) { TempData["Err"] = "Không hủy được phiếu tiếp nhận."; }
            return RedirectToAction("Details", new { id });
        }

        private TiepNhanFormViewModel Populate(TiepNhanFormViewModel model)
        {
            model.KhachHangOptions = _read.Query("SELECT MaKH,TenKH FROM dbo.KhachHang ORDER BY TenKH").AsEnumerable().Select(r => new System.Collections.Generic.KeyValuePair<string, string>(Convert.ToString(r[0]), Convert.ToString(r[1]))).ToList();
            model.ThuocOptions = _read.Query("SELECT MaThuoc,TenThuoc+N' '+ISNULL(HamLuong,N'')+CASE WHEN LaThuocKeDon=1 THEN N' (kê đơn)' ELSE N'' END FROM dbo.Thuoc WHERE TrangThai=N'DangKinhDoanh' ORDER BY TenThuoc").AsEnumerable().Select(r => new System.Collections.Generic.KeyValuePair<string, string>(Convert.ToString(r[0]), Convert.ToString(r[1]))).ToList();
            if (model.ChiTiet == null || model.ChiTiet.Count == 0) model.ChiTiet = new System.Collections.Generic.List<TiepNhanLineViewModel> { new TiepNhanLineViewModel() };
            return model;
        }

        private void CleanAndValidate(TiepNhanFormViewModel model)
        {
            if (model == null) { ModelState.AddModelError("", "Dữ liệu phiếu không hợp lệ."); return; }
            model.ChiTiet = (model.ChiTiet ?? new System.Collections.Generic.List<TiepNhanLineViewModel>()).Where(x => x != null && !string.IsNullOrWhiteSpace(x.MaThuoc)).ToList();
            if (model.ChiTiet.Count == 0) ModelState.AddModelError("ChiTiet", "Hãy chọn ít nhất một loại thuốc.");
            if (model.ChiTiet.Any(x => x.SoLuong <= 0)) ModelState.AddModelError("ChiTiet", "Số lượng thuốc phải lớn hơn 0.");
            if (model.ChiTiet.GroupBy(x => x.MaThuoc, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)) ModelState.AddModelError("ChiTiet", "Không chọn trùng thuốc; hãy cộng số lượng vào một dòng.");
            if (!string.IsNullOrWhiteSpace(model.TenKH) && string.IsNullOrWhiteSpace(model.MaKH))
            {
                if (!RegexPhone(model.SoDienThoai)) ModelState.AddModelError("SoDienThoai", "Số điện thoại không hợp lệ.");
                if (model.TenKH.Length > 150) ModelState.AddModelError("TenKH", "Tên khách hàng tối đa 150 ký tự.");
                if (!string.IsNullOrEmpty(model.DiaChi) && model.DiaChi.Length > 300) ModelState.AddModelError("DiaChi", "Địa chỉ tối đa 300 ký tự.");
            }
        }

        private static bool StaffIsActive(SqlConnection c, SqlTransaction tx, string id)
        { using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.NhanVien WHERE MaNV=@id AND TrangThai=N'DangLam'", c, tx)) { cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = id; return Convert.ToInt32(cmd.ExecuteScalar()) == 1; } }
        private static bool RegexPhone(string value) { return string.IsNullOrWhiteSpace(value) || System.Text.RegularExpressions.Regex.IsMatch(value, @"^[0-9+(). -]{8,20}$"); }
        private static object DbValue(string value) { return string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim(); }
        private static string SafeMessage(Exception ex) { return ex is SqlException ? ex.Message : ex.Message; }
    }
}
