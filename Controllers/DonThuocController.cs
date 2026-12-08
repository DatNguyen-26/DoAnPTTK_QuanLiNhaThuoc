using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    public class DonThuocController : Controller
    {
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string q)
        {
            var vm = new UiPageViewModel { Title = "Đơn thuốc", Breadcrumb = "Quản lý bán hàng", Description = "Đơn thuốc gắn với phiếu tiếp nhận và khách hàng.", EmptyMessage = "Chưa có đơn thuốc." };
            try { vm.Data = _read.Query("SELECT d.MaDonThuoc,d.SoDonThuoc,d.NgayKeDon,d.BacSiKeDon,ISNULL(k.TenKH,N'Khách lẻ') KhachHang,d.MaPhieuTiepNhan FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan LEFT JOIN dbo.KhachHang k ON k.MaKH=p.MaKH WHERE (@q=N'' OR d.MaDonThuoc LIKE @like OR d.SoDonThuoc LIKE @like OR k.TenKH LIKE @like) ORDER BY d.NgayKeDon DESC", new SqlParameter("@q", SqlDbType.NVarChar, 150) { Value = q ?? "" }, new SqlParameter("@like", SqlDbType.NVarChar, 160) { Value = "%" + (q ?? "") + "%" }); }
            catch (Exception) { vm.Data = new DataTable(); vm.Description = "Không tải được đơn thuốc."; }
            ViewBag.Query = q; return View(vm);
        }

        public ActionResult Create(string id) { return FormForReceipt(id, null); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(DonThuocFormViewModel model) { return Save(model); }

        public ActionResult Edit(string id)
        {
            var h = _read.Query("SELECT d.* FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan WHERE d.MaDonThuoc=@id AND p.TrangThai=N'DaXacNhan' AND NOT EXISTS(SELECT 1 FROM dbo.HoaDon h WHERE h.MaPhieuTiepNhan=d.MaPhieuTiepNhan)", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (h.Rows.Count == 0) return new HttpStatusCodeResult(404);
            var r = h.Rows[0]; var vm = new DonThuocFormViewModel { MaDonThuoc = id, MaPhieuTiepNhan = Convert.ToString(r["MaPhieuTiepNhan"]), SoDonThuoc = r["SoDonThuoc"] == DBNull.Value ? "" : Convert.ToString(r["SoDonThuoc"]), NgayKeDon = r["NgayKeDon"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["NgayKeDon"]), BacSiKeDon = r["BacSiKeDon"] == DBNull.Value ? "" : Convert.ToString(r["BacSiKeDon"]), CoSoKham = r["CoSoKham"] == DBNull.Value ? "" : Convert.ToString(r["CoSoKham"]), GhiChu = r["GhiChu"] == DBNull.Value ? "" : Convert.ToString(r["GhiChu"]) };
            foreach (DataRow d in _read.Query("SELECT MaThuoc,HamLuongKeDon,SoLuong,LieuDung,TanSuat,ThoiGianDung,HuongDanSuDung FROM dbo.ChiTietDonThuoc WHERE MaDonThuoc=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id }).Rows)
                vm.ChiTiet.Add(new DonThuocLineViewModel { MaThuoc = Convert.ToString(d["MaThuoc"]), HamLuongKeDon = S(d, "HamLuongKeDon"), SoLuong = Convert.ToInt32(d["SoLuong"]), LieuDung = S(d, "LieuDung"), TanSuat = S(d, "TanSuat"), ThoiGianDung = S(d, "ThoiGianDung"), HuongDanSuDung = S(d, "HuongDanSuDung") });
            return FormForReceipt(vm.MaPhieuTiepNhan, vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(DonThuocFormViewModel model) { return Save(model); }

        public ActionResult Details(string id)
        {
            var header = _read.Query("SELECT d.*,p.MaKH,ISNULL(k.TenKH,N'Khách lẻ') TenKhach FROM dbo.DonThuoc d JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=d.MaPhieuTiepNhan LEFT JOIN dbo.KhachHang k ON k.MaKH=p.MaKH WHERE d.MaDonThuoc=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (header.Rows.Count == 0) return HttpNotFound();
            ViewBag.Header = header.Rows[0]; ViewBag.Lines = _read.Query("SELECT x.*,t.TenThuoc,t.HamLuong FROM dbo.ChiTietDonThuoc x JOIN dbo.Thuoc t ON t.MaThuoc=x.MaThuoc WHERE x.MaDonThuoc=@id ORDER BY t.TenThuoc", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            return View();
        }

        private ActionResult FormForReceipt(string receiptId, DonThuocFormViewModel model)
        {
            var valid = _read.Query("SELECT p.MaPhieuTiepNhan,p.TrangThai FROM dbo.PhieuTiepNhan p WHERE p.MaPhieuTiepNhan=@id AND p.TrangThai=N'DaXacNhan' AND NOT EXISTS(SELECT 1 FROM dbo.HoaDon h WHERE h.MaPhieuTiepNhan=p.MaPhieuTiepNhan)", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = receiptId ?? "" });
            if (valid.Rows.Count == 0) return new HttpStatusCodeResult(409, "Phiếu tiếp nhận không tồn tại, đã hủy hoặc đã lập hóa đơn.");
            var vm = model ?? new DonThuocFormViewModel { MaPhieuTiepNhan = receiptId };
            var requested = _read.Query("SELECT t.MaThuoc,t.TenThuoc+N' '+ISNULL(t.HamLuong,N'') TenThuoc,c.SoLuongYeuCau FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaPhieuTiepNhan=@id AND t.LaThuocKeDon=1 ORDER BY t.TenThuoc", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = receiptId });
            vm.ThuocOptions = requested.AsEnumerable().Select(r => new System.Collections.Generic.KeyValuePair<string, string>(Convert.ToString(r["MaThuoc"]), Convert.ToString(r["TenThuoc"]))).ToList();
            if (vm.ThuocOptions.Count == 0) { TempData["Err"] = "Phiếu này không có thuốc kê đơn."; return RedirectToAction("Details", "TiepNhan", new { id = receiptId }); }
            if (vm.ChiTiet.Count == 0) foreach (DataRow r in requested.Rows) vm.ChiTiet.Add(new DonThuocLineViewModel { MaThuoc = Convert.ToString(r["MaThuoc"]), SoLuong = Convert.ToInt32(r["SoLuongYeuCau"]) });
            ViewBag.Edit = !string.IsNullOrEmpty(vm.MaDonThuoc); return View("Form", vm);
        }

        private ActionResult Save(DonThuocFormViewModel model)
        {
            model.ChiTiet = (model.ChiTiet ?? new System.Collections.Generic.List<DonThuocLineViewModel>()).Where(x => x != null && !string.IsNullOrWhiteSpace(x.MaThuoc)).ToList();
            if (model.ChiTiet.Count == 0) ModelState.AddModelError("ChiTiet", "Đơn thuốc phải có ít nhất một thuốc kê đơn.");
            if (model.ChiTiet.Any(x => x.SoLuong <= 0)) ModelState.AddModelError("ChiTiet", "Số lượng trên đơn phải lớn hơn 0.");
            if (model.ChiTiet.GroupBy(x => x.MaThuoc, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)) ModelState.AddModelError("ChiTiet", "Không chọn trùng thuốc trên đơn.");
            if (!ModelState.IsValid) return FormForReceipt(model.MaPhieuTiepNhan, model);
            try
            {
                var isNew = string.IsNullOrWhiteSpace(model.MaDonThuoc);
                var savedId = _write.InTransaction((c, tx) =>
                {
                    using (var guard = new SqlCommand("SELECT p.TrangThai FROM dbo.PhieuTiepNhan p WITH(UPDLOCK,HOLDLOCK) WHERE p.MaPhieuTiepNhan=@id AND NOT EXISTS(SELECT 1 FROM dbo.HoaDon h WHERE h.MaPhieuTiepNhan=p.MaPhieuTiepNhan)", c, tx))
                    { guard.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = model.MaPhieuTiepNhan; if (!Equals(guard.ExecuteScalar(), "DaXacNhan")) throw new InvalidOperationException("Phiếu đã chuyển trạng thái hoặc đã được lập hóa đơn."); }
                    var required = new System.Collections.Generic.Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    using (var cmd = new SqlCommand("SELECT c.MaThuoc,c.SoLuongYeuCau FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.Thuoc t ON t.MaThuoc=c.MaThuoc WHERE c.MaPhieuTiepNhan=@id AND t.LaThuocKeDon=1", c, tx)) { cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = model.MaPhieuTiepNhan; using (var rd = cmd.ExecuteReader()) while (rd.Read()) required[rd.GetString(0)] = rd.GetInt32(1); }
                    var provided = new System.Collections.Generic.HashSet<string>(model.ChiTiet.Select(x => x.MaThuoc), StringComparer.OrdinalIgnoreCase);
                    if (required.Count == 0 || required.Keys.Except(provided, StringComparer.OrdinalIgnoreCase).Any()) throw new InvalidOperationException("Phải ghi đủ các thuốc kê đơn trong phiếu tiếp nhận.");
                    if (model.ChiTiet.Any(x => !required.ContainsKey(x.MaThuoc) || x.SoLuong < required[x.MaThuoc])) throw new InvalidOperationException("Số lượng yêu cầu không được vượt số lượng trên đơn thuốc. Hãy sửa phiếu tiếp nhận nếu cần.");
                    var documentId = model.MaDonThuoc;
                    if (!isNew) { using (var ownership = new SqlCommand("SELECT COUNT(*) FROM dbo.DonThuoc WHERE MaDonThuoc=@id AND MaPhieuTiepNhan=@receipt", c, tx)) { ownership.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = documentId; ownership.Parameters.Add("@receipt", SqlDbType.VarChar, 20).Value = model.MaPhieuTiepNhan; if (Convert.ToInt32(ownership.ExecuteScalar()) != 1) throw new InvalidOperationException("Đơn thuốc không thuộc phiếu tiếp nhận này."); } }
                    if (isNew) documentId = SqlWriteRepository.NextCode(c, tx, "DonThuoc", "MaDonThuoc", "DT");
                    if (isNew)
                    {
                        using (var cmd = new SqlCommand("INSERT dbo.DonThuoc(MaDonThuoc,SoDonThuoc,NgayKeDon,BacSiKeDon,CoSoKham,MaPhieuTiepNhan,GhiChu) VALUES(@id,@so,@date,@doctor,@clinic,@receipt,@note)", c, tx))
                        { AddHeader(cmd, model, documentId); cmd.ExecuteNonQuery(); }
                    }
                    else
                    {
                        using (var cmd = new SqlCommand("UPDATE dbo.DonThuoc SET SoDonThuoc=@so,NgayKeDon=@date,BacSiKeDon=@doctor,CoSoKham=@clinic,GhiChu=@note WHERE MaDonThuoc=@id; DELETE dbo.ChiTietDonThuoc WHERE MaDonThuoc=@id", c, tx)) { AddHeader(cmd, model, documentId); cmd.ExecuteNonQuery(); }
                    }
                    foreach (var line in model.ChiTiet)
                    {
                        if (!required.ContainsKey(line.MaThuoc)) throw new InvalidOperationException("Thuốc trên đơn không thuộc phiếu tiếp nhận.");
                        using (var cmd = new SqlCommand("INSERT dbo.ChiTietDonThuoc(MaCTDonThuoc,MaDonThuoc,MaThuoc,HamLuongKeDon,SoLuong,LieuDung,TanSuat,ThoiGianDung,HuongDanSuDung) VALUES(@line,@id,@drug,@strength,@qty,@dose,@freq,@duration,@guide)", c, tx))
                        {
                            cmd.Parameters.Add("@line", SqlDbType.VarChar, 20).Value = "DTCT" + Guid.NewGuid().ToString("N").Substring(0, 16); cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = documentId; cmd.Parameters.Add("@drug", SqlDbType.VarChar, 20).Value = line.MaThuoc;
                            cmd.Parameters.Add("@strength", SqlDbType.NVarChar, 100).Value = Db(line.HamLuongKeDon); cmd.Parameters.Add("@qty", SqlDbType.Int).Value = line.SoLuong; cmd.Parameters.Add("@dose", SqlDbType.NVarChar, 200).Value = Db(line.LieuDung); cmd.Parameters.Add("@freq", SqlDbType.NVarChar, 100).Value = Db(line.TanSuat); cmd.Parameters.Add("@duration", SqlDbType.NVarChar, 100).Value = Db(line.ThoiGianDung); cmd.Parameters.Add("@guide", SqlDbType.NVarChar, 500).Value = Db(line.HuongDanSuDung); cmd.ExecuteNonQuery();
                        }
                    }
                    return documentId;
                });
                TempData["Ok"] = "Đã lưu đơn thuốc. Hệ thống chỉ ghi nhận chỉ dẫn đã được cung cấp."; return RedirectToAction("Details", new { id = savedId });
            }
            catch (Exception ex) { ModelState.AddModelError("", ex.Message); return FormForReceipt(model.MaPhieuTiepNhan, model); }
        }

        private static void AddHeader(SqlCommand cmd, DonThuocFormViewModel m, string id)
        {
            cmd.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = id; cmd.Parameters.Add("@so", SqlDbType.NVarChar, 100).Value = Db(m.SoDonThuoc); cmd.Parameters.Add("@date", SqlDbType.Date).Value = m.NgayKeDon.HasValue ? (object)m.NgayKeDon.Value.Date : DBNull.Value; cmd.Parameters.Add("@doctor", SqlDbType.NVarChar, 150).Value = Db(m.BacSiKeDon); cmd.Parameters.Add("@clinic", SqlDbType.NVarChar, 200).Value = Db(m.CoSoKham); cmd.Parameters.Add("@receipt", SqlDbType.VarChar, 20).Value = m.MaPhieuTiepNhan; cmd.Parameters.Add("@note", SqlDbType.NVarChar, 500).Value = Db(m.GhiChu);
        }
        private static object Db(string v) { return string.IsNullOrWhiteSpace(v) ? (object)DBNull.Value : v.Trim(); }
        private static string S(DataRow r, string c) { return r[c] == DBNull.Value ? "" : Convert.ToString(r[c]); }
    }
}
