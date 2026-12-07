using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>Danh mục lô thuốc. Quyền: QuanLy + Kho (AccessPolicy "lothuoc"). Tồn kho KHÔNG sửa ở đây.</summary>
    public class LoThuocController : DanhMucControllerBase
    {
        private static readonly string[] TrangThaiLo = { "DangBan", "TamNgung", "HetHan", "HuHong", "ChoXuLy" };

        public ActionResult Index(string q, string maThuoc, string trangThai)
        {
            var tt = Array.IndexOf(TrangThaiLo, trangThai) >= 0 ? trangThai : null;
            ViewBag.Q = q;
            ViewBag.MaThuoc = maThuoc ?? "";
            ViewBag.TrangThai = tt ?? "";
            DataTable data;
            try
            {
                ViewBag.DsThuoc = Items(Db.Query("SELECT MaThuoc, TenThuoc FROM dbo.Thuoc ORDER BY TenThuoc"), "MaThuoc", "TenThuoc");
                data = Db.Query(
                    "SELECT TOP (500) l.MaLo, l.SoLo, t.TenThuoc, t.DonViTinh, l.HanSuDung, l.SoLuongTon, l.ViTriLuuTru, l.TrangThai, " +
                    "DATEDIFF(DAY, CAST(GETDATE() AS DATE), l.HanSuDung) AS SoNgayConLai " +
                    "FROM dbo.LoThuoc l JOIN dbo.Thuoc t ON t.MaThuoc = l.MaThuoc " +
                    "WHERE (@q IS NULL OR l.SoLo LIKE @q OR l.MaLo LIKE @q OR t.TenThuoc LIKE @q) " +
                    "AND (@t IS NULL OR l.MaThuoc = @t) AND (@tt IS NULL OR l.TrangThai = @tt) ORDER BY l.HanSuDung, l.MaLo",
                    LikeParam("@q", q),
                    P("@t", SqlDbType.VarChar, 20, string.IsNullOrWhiteSpace(maThuoc) ? null : maThuoc),
                    P("@tt", SqlDbType.NVarChar, 30, tt));
            }
            catch (SqlException)
            {
                data = new DataTable();
                ViewBag.Loi = "Không tải được dữ liệu từ cơ sở dữ liệu.";
            }
            return View(data);
        }

        public ActionResult Create()
        {
            return View("Form", Fill(new LoThuocFormViewModel()));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(LoThuocFormViewModel m)
        {
            m.IsEdit = false;
            var hsd = DateTime.MinValue;
            if (!string.IsNullOrWhiteSpace(m.HanSuDung))
            {
                if (!TryHsd(m.HanSuDung, out hsd)) ModelState.AddModelError("HanSuDung", "Hạn sử dụng không hợp lệ.");
                else if (hsd.Date <= DateTime.Today) ModelState.AddModelError("HanSuDung", "Hạn sử dụng phải sau ngày hôm nay.");
            }
            if (!ModelState.IsValid) return View("Form", Fill(m));

            var soLo = m.SoLo.Trim();
            string ma = null;
            var err = RunTx((c, tx) =>
            {
                var tt = Scalar(c, tx, "SELECT TrangThai FROM dbo.Thuoc WHERE MaThuoc = @t", P("@t", SqlDbType.VarChar, 20, m.MaThuoc)) as string;
                if (tt == null) return "Thuốc không tồn tại.";
                if (tt != "DangKinhDoanh") return "Thuốc đã ngừng kinh doanh, không tạo lô mới được.";
                if (Count(c, tx, "SELECT COUNT(*) FROM dbo.LoThuoc WITH (UPDLOCK, HOLDLOCK) WHERE MaThuoc = @t AND SoLo = @s",
                        P("@t", SqlDbType.VarChar, 20, m.MaThuoc), P("@s", SqlDbType.VarChar, 50, soLo)) > 0)
                    return "Thuốc này đã có lô số " + soLo + ".";

                ma = SqlWriteRepository.NextCode(c, tx, "LoThuoc", "MaLo", "LO");
                ExecN(c, tx,
                    "INSERT dbo.LoThuoc(MaLo, SoLo, HanSuDung, SoLuongTon, TrangThai, MaThuoc, ViTriLuuTru) VALUES(@lo, @s, @h, 0, N'DangBan', @t, @vt)",
                    P("@lo", SqlDbType.VarChar, 20, ma),
                    P("@s", SqlDbType.VarChar, 50, soLo),
                    new SqlParameter("@h", SqlDbType.Date) { Value = hsd.Date },
                    P("@t", SqlDbType.VarChar, 20, m.MaThuoc),
                    P("@vt", SqlDbType.NVarChar, 100, Text(m.ViTriLuuTru)));
                return null;
            });

            if (err != null) { ModelState.AddModelError("", err); return View("Form", Fill(m)); }
            Ok("Đã tạo lô " + ma + " (tồn 0). Nhập thuốc vào lô qua phiếu nhập.");
            return RedirectToAction("Index");
        }

        public ActionResult Edit(string id)
        {
            var t = Db.Query(
                "SELECT l.MaLo, l.MaThuoc, l.SoLo, l.HanSuDung, l.ViTriLuuTru, l.TrangThai FROM dbo.LoThuoc l WHERE l.MaLo = @id",
                P("@id", SqlDbType.VarChar, 20, id ?? ""));
            if (t.Rows.Count == 0) return HttpNotFound();
            var r = t.Rows[0];
            return View("Form", Fill(new LoThuocFormViewModel
            {
                IsEdit = true,
                MaLo = S(r, "MaLo"),
                MaThuoc = S(r, "MaThuoc"),
                SoLo = S(r, "SoLo"),
                HanSuDung = ((DateTime)r["HanSuDung"]).ToString("yyyy-MM-dd"),
                ViTriLuuTru = S(r, "ViTriLuuTru"),
                TrangThai = S(r, "TrangThai")
            }));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(LoThuocFormViewModel m)
        {
            m.IsEdit = true;
            var hsd = DateTime.MinValue;
            if (Array.IndexOf(TrangThaiLo, m.TrangThai) < 0) ModelState.AddModelError("TrangThai", "Trạng thái không hợp lệ.");
            if (!string.IsNullOrWhiteSpace(m.HanSuDung))
            {
                if (!TryHsd(m.HanSuDung, out hsd)) ModelState.AddModelError("HanSuDung", "Hạn sử dụng không hợp lệ.");
                else if (m.TrangThai == "DangBan" && hsd.Date <= DateTime.Today)
                    ModelState.AddModelError("TrangThai", "Lô đã hết hạn, không thể đặt trạng thái Đang bán.");
            }
            if (!ModelState.IsValid) return View("Form", Fill(m));

            var soLo = m.SoLo.Trim();
            var err = RunTx((c, tx) =>
            {
                // Lấy mã thuốc từ DB, không tin giá trị gửi lên.
                var maThuoc = Scalar(c, tx, "SELECT MaThuoc FROM dbo.LoThuoc WITH (UPDLOCK) WHERE MaLo = @lo", P("@lo", SqlDbType.VarChar, 20, m.MaLo)) as string;
                if (maThuoc == null) return "Lô thuốc không tồn tại.";
                if (Count(c, tx, "SELECT COUNT(*) FROM dbo.LoThuoc WITH (UPDLOCK, HOLDLOCK) WHERE MaThuoc = @t AND SoLo = @s AND MaLo <> @lo",
                        P("@t", SqlDbType.VarChar, 20, maThuoc), P("@s", SqlDbType.VarChar, 50, soLo), P("@lo", SqlDbType.VarChar, 20, m.MaLo)) > 0)
                    return "Thuốc này đã có lô số " + soLo + ".";

                // Đặt lô sang Đang bán: thuốc phải còn kinh doanh, lô hư hỏng không được bán lại.
                if (m.TrangThai == "DangBan")
                {
                    var ttThuoc = Scalar(c, tx, "SELECT TrangThai FROM dbo.Thuoc WHERE MaThuoc = @t", P("@t", SqlDbType.VarChar, 20, maThuoc)) as string;
                    if (ttThuoc != "DangKinhDoanh") return "Thuốc đã ngừng kinh doanh, không thể đặt lô ở trạng thái Đang bán.";
                    var ttCu = Scalar(c, tx, "SELECT TrangThai FROM dbo.LoThuoc WHERE MaLo = @lo", P("@lo", SqlDbType.VarChar, 20, m.MaLo)) as string;
                    if (ttCu == "HuHong") return "Lô hư hỏng không thể chuyển lại Đang bán.";
                }

                ExecN(c, tx,
                    "UPDATE dbo.LoThuoc SET SoLo = @s, HanSuDung = @h, TrangThai = @tt, ViTriLuuTru = @vt WHERE MaLo = @lo",
                    P("@s", SqlDbType.VarChar, 50, soLo),
                    new SqlParameter("@h", SqlDbType.Date) { Value = hsd.Date },
                    P("@tt", SqlDbType.NVarChar, 30, m.TrangThai),
                    P("@vt", SqlDbType.NVarChar, 100, Text(m.ViTriLuuTru)),
                    P("@lo", SqlDbType.VarChar, 20, m.MaLo));
                return null;
            });

            if (err != null) { ModelState.AddModelError("", err); return View("Form", Fill(m)); }
            Ok("Đã cập nhật lô " + m.MaLo + ".");
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            var err = RunTx((c, tx) =>
            {
                var ton = Scalar(c, tx, "SELECT SoLuongTon FROM dbo.LoThuoc WITH (UPDLOCK) WHERE MaLo = @id", P("@id", SqlDbType.VarChar, 20, id));
                if (ton == null) return "Không tìm thấy lô thuốc.";
                if (Convert.ToInt32(ton) > 0) return "Lô còn tồn kho nên không xóa được. Hãy xử lý tồn (kiểm kê/điều chỉnh) trước.";
                ExecN(c, tx, "DELETE FROM dbo.LoThuoc WHERE MaLo = @id", P("@id", SqlDbType.VarChar, 20, id));
                return null;
            }, "Lô đã có phát sinh (nhập, bán, kiểm kê...) nên không xóa được. Hãy đổi trạng thái lô.");
            if (err != null) Fail(err); else Ok("Đã xóa lô " + id + ".");
            return RedirectToAction("Index");
        }

        /// <summary>Chuyển mọi lô đang bán đã quá hạn sang HetHan (tránh bán nhầm lô hết hạn).</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult CapNhatHetHan()
        {
            var n = 0;
            var err = RunTx((c, tx) =>
            {
                n = ExecN(c, tx, "UPDATE dbo.LoThuoc SET TrangThai = N'HetHan' WHERE TrangThai = N'DangBan' AND HanSuDung <= CAST(GETDATE() AS DATE)");
                return null;
            });
            if (err != null) Fail(err); else Ok(n == 0 ? "Không có lô nào quá hạn cần cập nhật." : "Đã chuyển " + n + " lô sang trạng thái Hết hạn.");
            return RedirectToAction("Index");
        }

        private static bool TryHsd(string s, out DateTime d)
        {
            return DateTime.TryParseExact((s ?? "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
        }

        private LoThuocFormViewModel Fill(LoThuocFormViewModel m)
        {
            if (m.IsEdit)
            {
                var t = Db.Query("SELECT t.TenThuoc, l.SoLuongTon FROM dbo.LoThuoc l JOIN dbo.Thuoc t ON t.MaThuoc = l.MaThuoc WHERE l.MaLo = @id",
                    P("@id", SqlDbType.VarChar, 20, m.MaLo ?? ""));
                if (t.Rows.Count > 0)
                {
                    m.TenThuoc = S(t.Rows[0], "TenThuoc");
                    m.SoLuongTon = Convert.ToInt32(t.Rows[0]["SoLuongTon"]);
                }
            }
            else
            {
                m.DanhSachThuoc = Items(Db.Query("SELECT MaThuoc, TenThuoc FROM dbo.Thuoc WHERE TrangThai = N'DangKinhDoanh' ORDER BY TenThuoc"), "MaThuoc", "TenThuoc");
            }
            return m;
        }
    }
}