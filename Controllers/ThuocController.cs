using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>Danh mục thuốc. Xem (Index): mọi vai trò. Thêm/sửa/xóa/ngừng KD: QuanLy (AccessPolicy "thuoc").</summary>
    public class ThuocController : DanhMucControllerBase
    {
        public ActionResult Index(string q, string trangThai)
        {
            var tt = (trangThai == "DangKinhDoanh" || trangThai == "NgungKinhDoanh") ? trangThai : null;
            ViewBag.Q = q;
            ViewBag.TrangThai = tt ?? "";
            DataTable data;
            try
            {
                data = Db.Query(
                    "SELECT TOP (500) t.MaThuoc, t.TenThuoc, t.HamLuong, t.DangBaoChe, t.DonViTinh, t.DonGiaBan, t.LaThuocKeDon, t.TrangThai, " +
                    "ISNULL((SELECT SUM(l.SoLuongTon) FROM dbo.LoThuoc l WHERE l.MaThuoc = t.MaThuoc AND l.TrangThai = N'DangBan'), 0) AS TonKho " +
                    "FROM dbo.Thuoc t WHERE (@q IS NULL OR t.TenThuoc LIKE @q OR t.MaThuoc LIKE @q) AND (@tt IS NULL OR t.TrangThai = @tt) " +
                    "ORDER BY t.TenThuoc",
                    LikeParam("@q", q), P("@tt", SqlDbType.NVarChar, 30, tt));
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
            return View("Form", new ThuocFormViewModel { TrangThai = "DangKinhDoanh" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(ThuocFormViewModel m)
        {
            m.IsEdit = false;
            if (!ModelState.IsValid) return View("Form", m);

            string ma = null;
            var err = RunTx((c, tx) =>
            {
                if (Trung(c, tx, m, "")) return "Đã có thuốc cùng tên, hàm lượng và dạng bào chế.";
                ma = SqlWriteRepository.NextCode(c, tx, "Thuoc", "MaThuoc", "THUOC");
                var ps = Fields(m);
                ps.Add(P("@ma", SqlDbType.VarChar, 20, ma));
                ExecN(c, tx,
                    "INSERT dbo.Thuoc(MaThuoc, TenThuoc, HamLuong, DangBaoChe, DonViTinh, DonGiaBan, NhaSanXuat, TacDung, TacDungPhu, LaThuocKeDon, TrangThai) " +
                    "VALUES(@ma, @ten, @hl, @dbc, @dvt, @gia, @nsx, @td, @tdp, @kd, N'DangKinhDoanh')", ps.ToArray());
                return null;
            });

            if (err != null) { ModelState.AddModelError("", err); return View("Form", m); }
            Ok("Đã thêm thuốc " + ma + ".");
            return RedirectToAction("Index");
        }

        public ActionResult Edit(string id)
        {
            var t = Db.Query(
                "SELECT MaThuoc, TenThuoc, HamLuong, DangBaoChe, DonViTinh, DonGiaBan, NhaSanXuat, TacDung, TacDungPhu, LaThuocKeDon, TrangThai " +
                "FROM dbo.Thuoc WHERE MaThuoc = @id", P("@id", SqlDbType.VarChar, 20, id ?? ""));
            if (t.Rows.Count == 0) return HttpNotFound();
            var r = t.Rows[0];
            return View("Form", new ThuocFormViewModel
            {
                IsEdit = true,
                MaThuoc = S(r, "MaThuoc"),
                TenThuoc = S(r, "TenThuoc"),
                HamLuong = S(r, "HamLuong"),
                DangBaoChe = S(r, "DangBaoChe"),
                DonViTinh = S(r, "DonViTinh"),
                DonGiaBan = Convert.ToDecimal(r["DonGiaBan"]),
                NhaSanXuat = S(r, "NhaSanXuat"),
                TacDung = S(r, "TacDung"),
                TacDungPhu = S(r, "TacDungPhu"),
                LaThuocKeDon = Convert.ToBoolean(r["LaThuocKeDon"]),
                TrangThai = S(r, "TrangThai")
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(ThuocFormViewModel m)
        {
            m.IsEdit = true;
            if (m.TrangThai != "DangKinhDoanh" && m.TrangThai != "NgungKinhDoanh")
                ModelState.AddModelError("TrangThai", "Trạng thái không hợp lệ.");
            if (!ModelState.IsValid) return View("Form", m);

            var err = RunTx((c, tx) =>
            {
                if (Trung(c, tx, m, m.MaThuoc ?? "")) return "Đã có thuốc khác cùng tên, hàm lượng và dạng bào chế.";
                var ps = Fields(m);
                ps.Add(P("@ma", SqlDbType.VarChar, 20, m.MaThuoc));
                ps.Add(P("@tt", SqlDbType.NVarChar, 30, m.TrangThai));
                var n = ExecN(c, tx,
                    "UPDATE dbo.Thuoc SET TenThuoc = @ten, HamLuong = @hl, DangBaoChe = @dbc, DonViTinh = @dvt, DonGiaBan = @gia, " +
                    "NhaSanXuat = @nsx, TacDung = @td, TacDungPhu = @tdp, LaThuocKeDon = @kd, TrangThai = @tt WHERE MaThuoc = @ma", ps.ToArray());
                return n == 0 ? "Không tìm thấy thuốc." : null;
            });

            if (err != null) { ModelState.AddModelError("", err); return View("Form", m); }
            Ok("Đã cập nhật thuốc " + m.MaThuoc + ".");
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult DoiTrangThai(string id)
        {
            var err = RunTx((c, tx) =>
            {
                var n = ExecN(c, tx,
                    "UPDATE dbo.Thuoc SET TrangThai = CASE TrangThai WHEN N'DangKinhDoanh' THEN N'NgungKinhDoanh' ELSE N'DangKinhDoanh' END WHERE MaThuoc = @id",
                    P("@id", SqlDbType.VarChar, 20, id));
                return n == 0 ? "Không tìm thấy thuốc." : null;
            });
            if (err != null) Fail(err); else Ok("Đã đổi trạng thái kinh doanh của " + id + ".");
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            var err = RunTx((c, tx) =>
            {
                var n = ExecN(c, tx, "DELETE FROM dbo.Thuoc WHERE MaThuoc = @id", P("@id", SqlDbType.VarChar, 20, id));
                return n == 0 ? "Không tìm thấy thuốc." : null;
            }, "Thuốc đã có lô, phiếu nhập, đơn hoặc hóa đơn nên không xóa được. Hãy dùng \"Ngừng KD\".");
            if (err != null) Fail(err); else Ok("Đã xóa thuốc " + id + ".");
            return RedirectToAction("Index");
        }

        private static bool Trung(SqlConnection c, SqlTransaction tx, ThuocFormViewModel m, string maLoaiTru)
        {
            // Khóa khi kiểm tra trùng để 2 người cùng thêm 1 thuốc không cùng lọt qua.
            return Count(c, tx,
                "SELECT COUNT(*) FROM dbo.Thuoc WITH (UPDLOCK, HOLDLOCK) WHERE TenThuoc = @ten AND ISNULL(HamLuong, N'') = @hl AND ISNULL(DangBaoChe, N'') = @dbc AND MaThuoc <> @ma",
                P("@ten", SqlDbType.NVarChar, 200, m.TenThuoc.Trim()),
                P("@hl", SqlDbType.NVarChar, 100, (m.HamLuong ?? "").Trim()),
                P("@dbc", SqlDbType.NVarChar, 100, (m.DangBaoChe ?? "").Trim()),
                P("@ma", SqlDbType.VarChar, 20, maLoaiTru)) > 0;
        }

        private static List<SqlParameter> Fields(ThuocFormViewModel m)
        {
            return new List<SqlParameter>
            {
                P("@ten", SqlDbType.NVarChar, 200, m.TenThuoc.Trim()),
                P("@hl", SqlDbType.NVarChar, 100, Text(m.HamLuong)),
                P("@dbc", SqlDbType.NVarChar, 100, Text(m.DangBaoChe)),
                P("@dvt", SqlDbType.NVarChar, 50, m.DonViTinh.Trim()),
                Money("@gia", m.DonGiaBan.Value),
                P("@nsx", SqlDbType.NVarChar, 200, Text(m.NhaSanXuat)),
                P("@td", SqlDbType.NVarChar, 500, Text(m.TacDung)),
                P("@tdp", SqlDbType.NVarChar, 500, Text(m.TacDungPhu)),
                new SqlParameter("@kd", SqlDbType.Bit) { Value = m.LaThuocKeDon }
            };
        }
    }
}