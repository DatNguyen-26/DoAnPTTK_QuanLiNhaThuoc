using System;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class KhachHangController : Controller
    {
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string q)
        {
            var vm = new UiPageViewModel { Title = "Khách hàng", Breadcrumb = "Quản lý bán hàng", Description = "Danh sách khách hàng và lịch sử giao dịch.", SearchHint = "Tên, mã hoặc số điện thoại", EmptyMessage = "Chưa có khách hàng phù hợp." };
            try
            {
                vm.Data = _read.Query("SELECT k.MaKH,k.TenKH,k.SoDienThoai,k.DiaChi,(SELECT COUNT(*) FROM dbo.HoaDon h WHERE h.MaKH=k.MaKH) AS SoHoaDon FROM dbo.KhachHang k WHERE (@q=N'' OR k.MaKH LIKE @like OR k.TenKH LIKE @like OR k.SoDienThoai LIKE @like) ORDER BY k.TenKH",
                    new SqlParameter("@q", SqlDbType.NVarChar, 150) { Value = q ?? "" }, new SqlParameter("@like", SqlDbType.NVarChar, 160) { Value = "%" + (q ?? "") + "%" });
            }
            catch (Exception) { vm.Data = new DataTable(); vm.Description = "Không tải được khách hàng. Kiểm tra kết nối và cấu trúc database."; }
            ViewBag.Query = q;
            return View(vm);
        }

        public ActionResult Create() { return View("Form", new KhachHangFormViewModel()); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(KhachHangFormViewModel model)
        {
            ValidatePhone(model);
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                var id = _write.InTransaction((c, tx) =>
                {
                    if (!string.IsNullOrWhiteSpace(model.SoDienThoai) && PhoneExists(c, tx, model.SoDienThoai, null)) throw new InvalidOperationException("Số điện thoại đã được sử dụng.");
                    var code = SqlWriteRepository.NextCode(c, tx, "KhachHang", "MaKH", "KH");
                    using (var cmd = new SqlCommand("INSERT dbo.KhachHang(MaKH,TenKH,SoDienThoai,DiaChi) VALUES(@id,@name,@phone,@address)", c, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = code;
                        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = model.TenKH.Trim();
                        cmd.Parameters.Add("@phone", SqlDbType.VarChar, 20).Value = DbValue(model.SoDienThoai);
                        cmd.Parameters.Add("@address", SqlDbType.NVarChar, 300).Value = DbValue(model.DiaChi);
                        cmd.ExecuteNonQuery();
                    }
                    return code;
                });
                TempData["Success"] = "Đã thêm khách hàng " + id + ".";
                return RedirectToAction("Details", new { id });
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("SoDienThoai", ex.Message); }
            catch (Exception) { ModelState.AddModelError("", "Không lưu được khách hàng. Vui lòng kiểm tra database."); }
            return View("Form", model);
        }

        public ActionResult Edit(string id)
        {
            var t = _read.Query("SELECT MaKH,TenKH,SoDienThoai,DiaChi FROM dbo.KhachHang WHERE MaKH=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (t.Rows.Count == 0) return HttpNotFound();
            var r = t.Rows[0];
            return View("Form", new KhachHangFormViewModel { MaKH = Convert.ToString(r["MaKH"]), TenKH = Convert.ToString(r["TenKH"]), SoDienThoai = r["SoDienThoai"] == DBNull.Value ? "" : Convert.ToString(r["SoDienThoai"]), DiaChi = r["DiaChi"] == DBNull.Value ? "" : Convert.ToString(r["DiaChi"]) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(KhachHangFormViewModel model)
        {
            ValidatePhone(model);
            if (!ModelState.IsValid) return View("Form", model);
            try
            {
                _write.InTransaction((c, tx) =>
                {
                    if (!string.IsNullOrWhiteSpace(model.SoDienThoai) && PhoneExists(c, tx, model.SoDienThoai, model.MaKH)) throw new InvalidOperationException("Số điện thoại đã được sử dụng.");
                    using (var cmd = new SqlCommand("UPDATE dbo.KhachHang SET TenKH=@name,SoDienThoai=@phone,DiaChi=@address WHERE MaKH=@id", c, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = model.MaKH;
                        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = model.TenKH.Trim();
                        cmd.Parameters.Add("@phone", SqlDbType.VarChar, 20).Value = DbValue(model.SoDienThoai);
                        cmd.Parameters.Add("@address", SqlDbType.NVarChar, 300).Value = DbValue(model.DiaChi);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("Không tìm thấy khách hàng.");
                    }
                    return 0;
                });
                TempData["Success"] = "Đã cập nhật khách hàng.";
                return RedirectToAction("Details", new { id = model.MaKH });
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("SoDienThoai", ex.Message); }
            catch (Exception) { ModelState.AddModelError("", "Không cập nhật được khách hàng."); }
            return View("Form", model);
        }

        public ActionResult Details(string id)
        {
            var t = _read.Query("SELECT MaKH,TenKH,SoDienThoai,DiaChi FROM dbo.KhachHang WHERE MaKH=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (t.Rows.Count == 0) return HttpNotFound();
            ViewBag.History = _read.Query("SELECT MaHoaDon,NgayLap,TongTien,TrangThai FROM dbo.HoaDon WHERE MaKH=@id ORDER BY NgayLap DESC", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            return View(t.Rows[0]);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            try
            {
                var count = Convert.ToInt32(_write.Scalar("SELECT (SELECT COUNT(*) FROM dbo.HoaDon WHERE MaKH=@id)+(SELECT COUNT(*) FROM dbo.PhieuTiepNhan WHERE MaKH=@id)", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" }));
                if (count > 0) TempData["Error"] = "Không thể xóa khách hàng đã có phiếu tiếp nhận hoặc hóa đơn.";
                else if (_write.Execute("DELETE dbo.KhachHang WHERE MaKH=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" }) == 0) TempData["Error"] = "Không tìm thấy khách hàng.";
                else TempData["Success"] = "Đã xóa khách hàng.";
            }
            catch (Exception) { TempData["Error"] = "Không thể xóa khách hàng có lịch sử giao dịch."; }
            return RedirectToAction("Index");
        }

        private void ValidatePhone(KhachHangFormViewModel model)
        {
            if (model == null) return;
            if (string.IsNullOrWhiteSpace(model.TenKH)) ModelState.AddModelError("TenKH", "Vui lòng nhập tên khách hàng.");
            if (!string.IsNullOrWhiteSpace(model.SoDienThoai) && !Regex.IsMatch(model.SoDienThoai.Trim(), @"^[0-9+(). -]{8,20}$")) ModelState.AddModelError("SoDienThoai", "Số điện thoại không hợp lệ.");
        }

        private static bool PhoneExists(SqlConnection c, SqlTransaction tx, string phone, string exceptId)
        {
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.KhachHang WITH(UPDLOCK,HOLDLOCK) WHERE SoDienThoai=@phone AND (@id IS NULL OR MaKH<>@id)", c, tx))
            {
                cmd.Parameters.Add("@phone", SqlDbType.VarChar, 20).Value = phone.Trim();
                cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = (object)exceptId ?? DBNull.Value;
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static object DbValue(string value) { return string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim(); }
    }
}
