using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;
using DoAnPTTK_QuanLiNhaThuoc.Security;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>Nhập thuốc: lập phiếu, thêm/xóa dòng, xác nhận (gọi sp_XacNhanPhieuNhap), hủy. Quyền: QuanLy + Kho (AccessPolicy "nhapthuoc").</summary>
    public class NhapThuocController : Controller
    {
        private readonly SqlWriteRepository _db = new SqlWriteRepository();

        private sealed class UserError : Exception
        {
            public UserError(string message) : base(message) { }
        }

        // ---------- Danh sách ----------
        public ActionResult Index(string trangThai)
        {
            var sql = "SELECT TOP (200) p.MaPhieuNhap, p.NgayNhap, p.SoChungTu, n.TenNCC, v.HoTen, p.TongTien, p.TrangThai, " +
                      "(SELECT COUNT(*) FROM dbo.ChiTietPhieuNhap c WHERE c.MaPhieuNhap = p.MaPhieuNhap) AS SoDong " +
                      "FROM dbo.PhieuNhap p JOIN dbo.NhaCungCap n ON n.MaNCC = p.MaNCC JOIN dbo.NhanVien v ON v.MaNV = p.MaNV";
            var ps = new List<SqlParameter>();
            if (trangThai == "ChoXacNhan" || trangThai == "DaXacNhan" || trangThai == "Huy")
            {
                sql += " WHERE p.TrangThai = @tt";
                ps.Add(P("@tt", SqlDbType.NVarChar, 30, trangThai));
            }
            sql += " ORDER BY p.NgayNhap DESC, p.MaPhieuNhap DESC";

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
            return View(FillNcc(new PhieuNhapCreateViewModel()));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(PhieuNhapCreateViewModel m)
        {
            if (!ModelState.IsValid) return View(FillNcc(m));

            var user = CurrentUser.Get(HttpContext);
            string ma;
            try
            {
                ma = _db.InTransaction<string>((c, tx) =>
                {
                    var co = Convert.ToInt32(Scalar(c, tx, "SELECT COUNT(*) FROM dbo.NhaCungCap WHERE MaNCC = @n",
                        P("@n", SqlDbType.VarChar, 20, m.MaNCC)));
                    if (co == 0) throw new UserError("Nhà cung cấp không tồn tại.");

                    var code = SqlWriteRepository.NextCode(c, tx, "PhieuNhap", "MaPhieuNhap", "PN");
                    Exec(c, tx,
                        "INSERT dbo.PhieuNhap(MaPhieuNhap, MaNCC, MaNV, SoChungTu, GhiChu) VALUES(@ma, @ncc, @nv, @ct, @gc)",
                        P("@ma", SqlDbType.VarChar, 20, code),
                        P("@ncc", SqlDbType.VarChar, 20, m.MaNCC),
                        P("@nv", SqlDbType.VarChar, 20, user.MaNV),
                        P("@ct", SqlDbType.NVarChar, 100, Text(m.SoChungTu)),
                        P("@gc", SqlDbType.NVarChar, 500, Text(m.GhiChu)));
                    return code;
                });
            }
            catch (UserError ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(FillNcc(m));
            }
            catch (SqlException)
            {
                ModelState.AddModelError("", "Không lưu được vào cơ sở dữ liệu. Vui lòng thử lại.");
                return View(FillNcc(m));
            }

            TempData["Ok"] = "Đã tạo phiếu " + ma + ". Thêm các dòng thuốc rồi xác nhận.";
            return RedirectToAction("Details", new { id = ma });
        }

        // ---------- Chi tiết phiếu ----------
        public ActionResult Details(string id)
        {
            var vm = LoadDetails(id, null);
            if (vm == null) return HttpNotFound();
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult AddLine([Bind(Prefix = "Form")] ChiTietNhapViewModel m)
        {
            DateTime hsd = DateTime.MinValue;
            var hasHsd = false;
            if (!string.IsNullOrWhiteSpace(m.HanSuDung))
            {
                hasHsd = DateTime.TryParseExact(m.HanSuDung.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out hsd);
                if (!hasHsd) ModelState.AddModelError("Form.HanSuDung", "Hạn sử dụng không hợp lệ.");
            }
            if (!ModelState.IsValid) return DetailsWithForm(m);

            var soLo = m.SoLo.Trim();
            var soLuong = m.SoLuongNhap.Value;
            var donGia = m.DonGiaNhap.Value;

            string error;
            try
            {
                error = _db.InTransaction<string>((c, tx) =>
                {
                    var st = Scalar(c, tx, "SELECT TrangThai FROM dbo.PhieuNhap WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuNhap = @p",
                        P("@p", SqlDbType.VarChar, 20, m.MaPhieuNhap)) as string;
                    if (st == null) return "Phiếu nhập không tồn tại.";
                    if (st != "ChoXacNhan") return "Chỉ thêm được thuốc vào phiếu đang chờ xác nhận.";

                    var tt = Scalar(c, tx, "SELECT TrangThai FROM dbo.Thuoc WHERE MaThuoc = @t",
                        P("@t", SqlDbType.VarChar, 20, m.MaThuoc)) as string;
                    if (tt == null) return "Thuốc không tồn tại.";
                    if (tt != "DangKinhDoanh") return "Thuốc đã ngừng kinh doanh, không nhập thêm được.";

                    // Tìm lô theo (thuốc, số lô). Có rồi thì dùng, chưa có thì tạo lô mới với tồn 0.
                    string maLo = null;
                    using (var cmd = Cmd(c, tx,
                        "SELECT TOP (1) MaLo, TrangThai, HanSuDung FROM dbo.LoThuoc WHERE MaThuoc = @t AND SoLo = @s ORDER BY MaLo",
                        P("@t", SqlDbType.VarChar, 20, m.MaThuoc), P("@s", SqlDbType.VarChar, 50, soLo)))
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            maLo = rd.GetString(0);
                            if (rd.GetString(1) != "DangBan") return "Lô " + soLo + " không ở trạng thái đang bán, không nhập thêm được.";
                            if (rd.GetDateTime(2).Date <= DateTime.Today) return "Lô " + soLo + " đã hết hạn, không nhập thêm được.";
                        }
                    }

                    if (maLo == null)
                    {
                        if (!hasHsd) return "Lô mới cần nhập hạn sử dụng.";
                        if (hsd.Date <= DateTime.Today) return "Hạn sử dụng phải sau ngày hôm nay.";
                        maLo = SqlWriteRepository.NextCode(c, tx, "LoThuoc", "MaLo", "LO");
                        Exec(c, tx,
                            "INSERT dbo.LoThuoc(MaLo, SoLo, HanSuDung, SoLuongTon, TrangThai, MaThuoc, ViTriLuuTru) VALUES(@lo, @s, @h, 0, N'DangBan', @t, @vt)",
                            P("@lo", SqlDbType.VarChar, 20, maLo),
                            P("@s", SqlDbType.VarChar, 50, soLo),
                            new SqlParameter("@h", SqlDbType.Date) { Value = hsd.Date },
                            P("@t", SqlDbType.VarChar, 20, m.MaThuoc),
                            P("@vt", SqlDbType.NVarChar, 100, Text(m.ViTriLuuTru)));
                    }

                    var maCT = SqlWriteRepository.NextCode(c, tx, "ChiTietPhieuNhap", "MaCTPN", "CTPN");
                    Exec(c, tx,
                        "INSERT dbo.ChiTietPhieuNhap(MaCTPN, SoLuongNhap, DonGiaNhap, ThanhTien, MaPhieuNhap, MaThuoc, MaLo) VALUES(@ct, @sl, @gia, @tt, @p, @t, @lo)",
                        P("@ct", SqlDbType.VarChar, 20, maCT),
                        new SqlParameter("@sl", SqlDbType.Int) { Value = soLuong },
                        Money("@gia", donGia),
                        Money("@tt", donGia * soLuong),
                        P("@p", SqlDbType.VarChar, 20, m.MaPhieuNhap),
                        P("@t", SqlDbType.VarChar, 20, m.MaThuoc),
                        P("@lo", SqlDbType.VarChar, 20, maLo));
                    CapNhatTong(c, tx, m.MaPhieuNhap);
                    return null;
                });
            }
            catch (SqlException)
            {
                error = "Không lưu được vào cơ sở dữ liệu. Vui lòng thử lại.";
            }

            if (error != null)
            {
                ModelState.AddModelError("", error);
                return DetailsWithForm(m);
            }
            TempData["Ok"] = "Đã thêm dòng thuốc.";
            return RedirectToAction("Details", new { id = m.MaPhieuNhap });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult RemoveLine(string id, string maCT)
        {
            string error;
            try
            {
                error = _db.InTransaction<string>((c, tx) =>
                {
                    var st = Scalar(c, tx, "SELECT TrangThai FROM dbo.PhieuNhap WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuNhap = @p",
                        P("@p", SqlDbType.VarChar, 20, id)) as string;
                    if (st == null) return "Phiếu nhập không tồn tại.";
                    if (st != "ChoXacNhan") return "Chỉ xóa được dòng của phiếu đang chờ xác nhận.";
                    Exec(c, tx, "DELETE FROM dbo.ChiTietPhieuNhap WHERE MaCTPN = @ct AND MaPhieuNhap = @p",
                        P("@ct", SqlDbType.VarChar, 20, maCT), P("@p", SqlDbType.VarChar, 20, id));
                    CapNhatTong(c, tx, id);
                    return null;
                });
            }
            catch (SqlException) { error = "Không xóa được do lỗi cơ sở dữ liệu."; }

            if (error != null) TempData["Err"] = error; else TempData["Ok"] = "Đã xóa dòng thuốc.";
            return RedirectToAction("Details", new { id });
        }

        // ---------- Xác nhận / Hủy ----------
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Confirm(string id)
        {
            try
            {
                // Gọi thẳng proc (không bọc transaction ngoài) để lỗi THROW của proc trả về đúng thông báo tiếng Việt.
                var t = _db.Query("EXEC dbo.sp_XacNhanPhieuNhap @MaPhieuNhap = @ma", P("@ma", SqlDbType.VarChar, 20, id));
                TempData["Ok"] = t.Rows.Count > 0 ? Convert.ToString(t.Rows[0][0]) : "Đã xác nhận phiếu nhập.";
            }
            catch (SqlException ex)
            {
                TempData["Err"] = ex.Number >= 50000 ? ex.Message : "Không xác nhận được do lỗi cơ sở dữ liệu.";
            }
            return RedirectToAction("Details", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Cancel(string id)
        {
            try
            {
                var n = _db.Execute("UPDATE dbo.PhieuNhap SET TrangThai = N'Huy' WHERE MaPhieuNhap = @p AND TrangThai = N'ChoXacNhan'",
                    P("@p", SqlDbType.VarChar, 20, id));
                if (n > 0) TempData["Ok"] = "Đã hủy phiếu nhập.";
                else TempData["Err"] = "Chỉ hủy được phiếu đang chờ xác nhận.";
            }
            catch (SqlException) { TempData["Err"] = "Không hủy được do lỗi cơ sở dữ liệu."; }
            return RedirectToAction("Details", new { id });
        }

        // ---------- Hàm phụ ----------
        private ActionResult DetailsWithForm(ChiTietNhapViewModel form)
        {
            var vm = LoadDetails(form.MaPhieuNhap, form);
            if (vm == null) return HttpNotFound();
            return View("Details", vm);
        }

        private PhieuNhapDetailsViewModel LoadDetails(string id, ChiTietNhapViewModel form)
        {
            var p = _db.Query(
                "SELECT p.MaPhieuNhap, p.NgayNhap, p.TongTien, p.TrangThai, p.SoChungTu, p.GhiChu, n.TenNCC, v.HoTen " +
                "FROM dbo.PhieuNhap p JOIN dbo.NhaCungCap n ON n.MaNCC = p.MaNCC JOIN dbo.NhanVien v ON v.MaNV = p.MaNV " +
                "WHERE p.MaPhieuNhap = @id", P("@id", SqlDbType.VarChar, 20, id ?? ""));
            if (p.Rows.Count == 0) return null;
            var r = p.Rows[0];

            var dong = _db.Query(
                "SELECT c.MaCTPN, t.TenThuoc, t.DonViTinh, l.SoLo, l.HanSuDung, c.SoLuongNhap, c.DonGiaNhap, c.ThanhTien " +
                "FROM dbo.ChiTietPhieuNhap c JOIN dbo.Thuoc t ON t.MaThuoc = c.MaThuoc " +
                "JOIN dbo.LoThuoc l ON l.MaLo = c.MaLo AND l.MaThuoc = c.MaThuoc " +
                "WHERE c.MaPhieuNhap = @id ORDER BY c.MaCTPN", P("@id", SqlDbType.VarChar, 20, id));

            var thuoc = _db.Query("SELECT MaThuoc, TenThuoc, HamLuong FROM dbo.Thuoc WHERE TrangThai = N'DangKinhDoanh' ORDER BY TenThuoc");

            form = form ?? new ChiTietNhapViewModel();
            form.MaPhieuNhap = Convert.ToString(r["MaPhieuNhap"]);

            return new PhieuNhapDetailsViewModel
            {
                MaPhieuNhap = Convert.ToString(r["MaPhieuNhap"]),
                NgayNhap = Convert.ToDateTime(r["NgayNhap"]),
                TongTien = dong.Rows.Cast<DataRow>().Sum(x => Convert.ToDecimal(x["ThanhTien"])),
                TrangThai = Convert.ToString(r["TrangThai"]),
                SoChungTu = Convert.ToString(r["SoChungTu"]),
                GhiChu = Convert.ToString(r["GhiChu"]),
                TenNCC = Convert.ToString(r["TenNCC"]),
                NguoiLap = Convert.ToString(r["HoTen"]),
                Dong = dong,
                Form = form,
                DanhSachThuoc = thuoc.Rows.Cast<DataRow>().Select(x => new SelectListItem
                {
                    Value = Convert.ToString(x["MaThuoc"]),
                    Text = Convert.ToString(x["TenThuoc"])
                }).ToList()
            };
        }

        private PhieuNhapCreateViewModel FillNcc(PhieuNhapCreateViewModel m)
        {
            var t = _db.Query("SELECT MaNCC, TenNCC FROM dbo.NhaCungCap ORDER BY TenNCC");
            m.DanhSachNCC = t.Rows.Cast<DataRow>().Select(x => new SelectListItem
            {
                Value = Convert.ToString(x["MaNCC"]),
                Text = Convert.ToString(x["TenNCC"])
            }).ToList();
            return m;
        }

        private static void CapNhatTong(SqlConnection c, SqlTransaction tx, string maPhieu)
        {
            Exec(c, tx,
                "UPDATE dbo.PhieuNhap SET TongTien = (SELECT ISNULL(SUM(ThanhTien), 0) FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap = @p) WHERE MaPhieuNhap = @p",
                P("@p", SqlDbType.VarChar, 20, maPhieu));
        }

        private static SqlParameter P(string name, SqlDbType type, int size, object value)
        {
            return new SqlParameter(name, type, size) { Value = value ?? DBNull.Value };
        }

        private static SqlParameter Money(string name, decimal value)
        {
            return new SqlParameter(name, SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = value };
        }

        private static object Text(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s.Trim();
        }

        private static SqlCommand Cmd(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            var cmd = new SqlCommand(sql, c, tx);
            if (ps != null) cmd.Parameters.AddRange(ps);
            return cmd;
        }

        private static object Scalar(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            using (var cmd = Cmd(c, tx, sql, ps)) return cmd.ExecuteScalar();
        }

        private static void Exec(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            using (var cmd = Cmd(c, tx, sql, ps)) cmd.ExecuteNonQuery();
        }
    }
}