using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using DoAnPTTK_QuanLiNhaThuoc.Security;
using static DoAnPTTK_QuanLiNhaThuoc.DataAccess.SqlHelper;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>
    /// Kiểm kê kho. QuanLy + Kho vào được (AccessPolicy "kiemke"); riêng action Review (duyệt/trả) chỉ QuanLy ("kiemke/review").
    /// </summary>
    public class KiemKeController : Controller
    {
        private readonly SqlWriteRepository _db = new SqlWriteRepository();

        private sealed class UserError : Exception
        {
            public UserError(string message) : base(message) { }
        }

        // ---------- Danh sách ----------
        public ActionResult Index(string trangThai)
        {
            var sql = "SELECT TOP (200) k.MaPhieuKiemKe, k.NgayKiemKe, k.TrangThai, k.DaDieuChinh, v.HoTen, " +
                      "(SELECT COUNT(*) FROM dbo.ChiTietKiemKe c WHERE c.MaPhieuKiemKe = k.MaPhieuKiemKe) AS SoLo, " +
                      "(SELECT COUNT(*) FROM dbo.ChiTietKiemKe c WHERE c.MaPhieuKiemKe = k.MaPhieuKiemKe AND c.ChenhLech <> 0) AS SoLoLech " +
                      "FROM dbo.PhieuKiemKe k JOIN dbo.NhanVien v ON v.MaNV = k.MaNV";
            var ps = new List<SqlParameter>();
            if (trangThai == "Nhap" || trangThai == "ChoDuyet" || trangThai == "DaDuyet" || trangThai == "YeuCauKiemTraLai")
            {
                sql += " WHERE k.TrangThai = @tt";
                ps.Add(P("@tt", SqlDbType.NVarChar, 30, trangThai));
            }
            sql += " ORDER BY k.NgayKiemKe DESC, k.MaPhieuKiemKe DESC";

            ViewBag.TrangThai = trangThai ?? "";
            DataTable data;
            try { data = _db.Query(sql, ps.ToArray()); }
            catch (SqlException)
            {
                data = new DataTable();
                ViewBag.Loi = "Không tải được dữ liệu từ cơ sở dữ liệu.";
            }
            return View(data);
        }

        // ---------- Lập phiếu ----------
        public ActionResult Create()
        {
            return View(new KiemKeCreateViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(KiemKeCreateViewModel m)
        {
            if (!ModelState.IsValid) return View(m);

            var user = CurrentUser.Get(HttpContext);
            string ma;
            try
            {
                ma = _db.InTransaction<string>((c, tx) =>
                {
                    var lots = new List<KeyValuePair<string, int>>();
                    using (var cmd = Cmd(c, tx, "SELECT MaLo, SoLuongTon FROM dbo.LoThuoc ORDER BY MaLo"))
                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read()) lots.Add(new KeyValuePair<string, int>(rd.GetString(0), rd.GetInt32(1)));
                    if (lots.Count == 0) throw new UserError("Chưa có lô thuốc nào để kiểm kê.");

                    var code = SqlWriteRepository.NextCode(c, tx, "PhieuKiemKe", "MaPhieuKiemKe", "KK");
                    Exec(c, tx, "INSERT dbo.PhieuKiemKe(MaPhieuKiemKe, GhiChu, MaNV) VALUES(@ma, @gc, @nv)",
                        P("@ma", SqlDbType.VarChar, 20, code),
                        P("@gc", SqlDbType.NVarChar, 500, Text(m.GhiChu)),
                        P("@nv", SqlDbType.VarChar, 20, user.MaNV));

                    foreach (var lot in lots)
                    {
                        var ct = SqlWriteRepository.NextCode(c, tx, "ChiTietKiemKe", "MaCTKK", "CTKK");
                        // Mặc định thực tế = hệ thống (chênh lệch 0); nhân viên sửa ở bước sau.
                        Exec(c, tx,
                            "INSERT dbo.ChiTietKiemKe(MaCTKK, SoLuongHeThong, SoLuongThucTe, ChenhLech, TinhTrang, MaPhieuKiemKe, MaLo) " +
                            "VALUES(@ct, @sl, @sl, 0, N'Tot', @p, @lo)",
                            P("@ct", SqlDbType.VarChar, 20, ct), PInt("@sl", lot.Value),
                            P("@p", SqlDbType.VarChar, 20, code), P("@lo", SqlDbType.VarChar, 20, lot.Key));
                    }
                    return code;
                });
            }
            catch (UserError ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(m);
            }
            catch (SqlException)
            {
                ModelState.AddModelError("", "Không lưu được vào cơ sở dữ liệu. Vui lòng thử lại.");
                return View(m);
            }

            TempData["Ok"] = "Đã tạo phiếu " + ma + ". Nhập số lượng thực tế cho từng lô rồi gửi duyệt.";
            return RedirectToAction("Details", new { id = ma });
        }

        // ---------- Chi tiết ----------
        public ActionResult Details(string id)
        {
            return Show(id, null);
        }

        private ActionResult Show(string id, List<KiemKeLineInput> posted)
        {
            var vm = KiemKeQueries.Load(_db, id);
            if (vm == null) return HttpNotFound();
            vm.CoQuyenDuyet = CurrentUser.Get(HttpContext).Role == AppRole.QuanLy;
            if (posted != null)
                vm.Nhap = posted.Where(l => l.MaCTKK != null).GroupBy(l => l.MaCTKK).ToDictionary(g => g.Key, g => g.First());
            return View("Details", vm);
        }

        // ---------- Lưu số liệu / Gửi duyệt ----------
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult SaveLines(KiemKeSaveViewModel m, string submit)
        {
            var id = m.MaPhieuKiemKe;
            var lines = m.Lines ?? new List<KiemKeLineInput>();
            if (lines.Count == 0)
            {
                TempData["Err"] = "Không có dữ liệu để lưu.";
                return RedirectToAction("Details", new { id });
            }

            for (var i = 0; i < lines.Count; i++)
            {
                var l = lines[i];
                if (!l.SoLuongThucTe.HasValue || l.SoLuongThucTe.Value < 0)
                    ModelState.AddModelError("", "Dòng " + (i + 1) + ": số lượng thực tế phải là số nguyên từ 0 trở lên.");
                if (!KiemKeUi.TinhTrangHopLe(l.TinhTrang))
                    ModelState.AddModelError("", "Dòng " + (i + 1) + ": tình trạng không hợp lệ.");
                if ((l.NguyenNhanChenhLech ?? "").Length > 500 || (l.GhiChu ?? "").Length > 500)
                    ModelState.AddModelError("", "Dòng " + (i + 1) + ": nguyên nhân/ghi chú tối đa 500 ký tự.");
            }
            if (!ModelState.IsValid) return Show(id, lines);

            string error;
            try
            {
                error = _db.InTransaction<string>((c, tx) =>
                {
                    string st = null;
                    var done = false;
                    using (var cmd = Cmd(c, tx,
                        "SELECT TrangThai, DaDieuChinh FROM dbo.PhieuKiemKe WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuKiemKe = @p",
                        P("@p", SqlDbType.VarChar, 20, id)))
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read()) { st = rd.GetString(0); done = rd.GetBoolean(1); }
                    }
                    if (st == null) return "Phiếu kiểm kê không tồn tại.";
                    if (done || (st != "Nhap" && st != "YeuCauKiemTraLai"))
                        return "Chỉ sửa được phiếu ở trạng thái Nháp hoặc Yêu cầu kiểm tra lại.";

                    foreach (var l in lines)
                    {
                        // Chênh lệch luôn tính ở server: thực tế - hệ thống (BR-09).
                        Exec(c, tx,
                            "UPDATE dbo.ChiTietKiemKe SET SoLuongThucTe = @tt, ChenhLech = @tt - SoLuongHeThong, TinhTrang = @tinh, " +
                            "NguyenNhanChenhLech = @nn, GhiChu = @gc WHERE MaCTKK = @ct AND MaPhieuKiemKe = @p",
                            PInt("@tt", l.SoLuongThucTe.Value),
                            P("@tinh", SqlDbType.NVarChar, 50, l.TinhTrang),
                            P("@nn", SqlDbType.NVarChar, 500, Text(l.NguyenNhanChenhLech)),
                            P("@gc", SqlDbType.NVarChar, 500, Text(l.GhiChu)),
                            P("@ct", SqlDbType.VarChar, 20, l.MaCTKK),
                            P("@p", SqlDbType.VarChar, 20, id));
                    }
                    return null;
                });
            }
            catch (SqlException) { error = "Không lưu được vào cơ sở dữ liệu. Vui lòng thử lại."; }

            if (error != null)
            {
                ModelState.AddModelError("", error);
                return Show(id, lines);
            }

            if (submit == "send")
            {
                try
                {
                    var t = _db.Query("EXEC dbo.sp_GuiPhieuKiemKe @MaPhieuKiemKe = @ma", P("@ma", SqlDbType.VarChar, 20, id));
                    TempData["Ok"] = t.Rows.Count > 0 ? Convert.ToString(t.Rows[0][0]) : "Đã gửi phiếu chờ duyệt.";
                }
                catch (SqlException ex)
                {
                    TempData["Err"] = "Đã lưu nhưng chưa gửi được: " + (ex.Number >= 50000 ? ex.Message : "lỗi cơ sở dữ liệu.");
                }
            }
            else
            {
                TempData["Ok"] = "Đã lưu phiếu kiểm kê.";
            }
            return RedirectToAction("Details", new { id });
        }

        // ---------- Quản lý duyệt / trả (BR-10: chỉ QuanLy, do AccessPolicy "kiemke/review") ----------
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Review(string id, string ketQua, string lyDo)
        {
            var user = CurrentUser.Get(HttpContext);
            if (ketQua != "DaDuyet" && ketQua != "YeuCauKiemTraLai")
            {
                TempData["Err"] = "Kết quả duyệt không hợp lệ.";
                return RedirectToAction("Details", new { id });
            }
            if (ketQua == "YeuCauKiemTraLai" && string.IsNullOrWhiteSpace(lyDo))
            {
                TempData["Err"] = "Phải nhập lý do khi trả phiếu về kiểm tra lại.";
                return RedirectToAction("Details", new { id });
            }

            try
            {
                var t = _db.Query(
                    "EXEC dbo.sp_DuyetPhieuKiemKe @MaPhieuKiemKe = @ma, @MaNVDuyet = @nv, @KetQua = @kq, @LyDoTraLai = @ld",
                    P("@ma", SqlDbType.VarChar, 20, id),
                    P("@nv", SqlDbType.VarChar, 20, user.MaNV),
                    P("@kq", SqlDbType.NVarChar, 30, ketQua),
                    P("@ld", SqlDbType.NVarChar, 500, ketQua == "DaDuyet" ? null : lyDo.Trim()));
                TempData["Ok"] = t.Rows.Count > 0 ? Convert.ToString(t.Rows[0][0]) : "Đã cập nhật kết quả kiểm kê.";
            }
            catch (SqlException ex)
            {
                TempData["Err"] = ex.Number >= 50000 ? ex.Message : "Không cập nhật được do lỗi cơ sở dữ liệu.";
            }
            return RedirectToAction("Details", new { id });
        }

        // ---------- Xóa phiếu nháp ----------
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            string error;
            try
            {
                error = _db.InTransaction<string>((c, tx) =>
                {
                    string st = null;
                    var done = false;
                    using (var cmd = Cmd(c, tx,
                        "SELECT TrangThai, DaDieuChinh FROM dbo.PhieuKiemKe WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuKiemKe = @p",
                        P("@p", SqlDbType.VarChar, 20, id)))
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read()) { st = rd.GetString(0); done = rd.GetBoolean(1); }
                    }
                    if (st == null) return "Phiếu kiểm kê không tồn tại.";
                    if (st != "Nhap" || done) return "Chỉ xóa được phiếu đang ở trạng thái Nháp.";
                    Exec(c, tx, "DELETE FROM dbo.ChiTietKiemKe WHERE MaPhieuKiemKe = @p", P("@p", SqlDbType.VarChar, 20, id));
                    Exec(c, tx, "DELETE FROM dbo.PhieuKiemKe WHERE MaPhieuKiemKe = @p", P("@p", SqlDbType.VarChar, 20, id));
                    return null;
                });
            }
            catch (SqlException) { error = "Không xóa được do lỗi cơ sở dữ liệu."; }

            if (error != null)
            {
                TempData["Err"] = error;
                return RedirectToAction("Details", new { id });
            }
            TempData["Ok"] = "Đã xóa phiếu nháp " + id + ".";
            return RedirectToAction("Index");
        }
    }
}