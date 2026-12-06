using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>Danh mục nhà cung cấp. Quyền: QuanLy + Kho (AccessPolicy "nhacungcap").</summary>
    public class NhaCungCapController : DanhMucControllerBase
    {
        private const string TrungSdt = "Số điện thoại này đã thuộc nhà cung cấp khác.";

        public ActionResult Index(string q)
        {
            ViewBag.Q = q;
            DataTable data;
            try
            {
                data = Db.Query(
                    "SELECT TOP (500) n.MaNCC, n.TenNCC, n.DiaChi, n.SoDienThoai, n.Email, " +
                    "(SELECT COUNT(*) FROM dbo.PhieuNhap p WHERE p.MaNCC = n.MaNCC) AS SoPhieu " +
                    "FROM dbo.NhaCungCap n WHERE (@q IS NULL OR n.TenNCC LIKE @q OR n.MaNCC LIKE @q OR n.SoDienThoai LIKE @q) ORDER BY n.TenNCC",
                    LikeParam("@q", q));
            }
            catch (SqlException)
            {
                data = new DataTable();
                ViewBag.Loi = "Không tải được dữ liệu từ cơ sở dữ liệu.";
            }
            return View(data);
        }

        public ActionResult Create() { return View("Form", new NhaCungCapFormViewModel()); }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Create(NhaCungCapFormViewModel m)
        {
            m.IsEdit = false;
            if (!ModelState.IsValid) return View("Form", m);

            string ma = null;
            var err = RunTx((c, tx) =>
            {
                ma = SqlWriteRepository.NextCode(c, tx, "NhaCungCap", "MaNCC", "NCC");
                var ps = Fields(m);
                ps.Add(P("@ma", SqlDbType.VarChar, 20, ma));
                ExecN(c, tx, "INSERT dbo.NhaCungCap(MaNCC, TenNCC, DiaChi, SoDienThoai, Email) VALUES(@ma, @ten, @dc, @sdt, @em)", ps.ToArray());
                return null;
            }, null, TrungSdt);

            if (err != null) { ModelState.AddModelError("", err); return View("Form", m); }
            Ok("Đã thêm nhà cung cấp " + ma + ".");
            return RedirectToAction("Index");
        }

        public ActionResult Edit(string id)
        {
            var t = Db.Query("SELECT MaNCC, TenNCC, DiaChi, SoDienThoai, Email FROM dbo.NhaCungCap WHERE MaNCC = @id", P("@id", SqlDbType.VarChar, 20, id ?? ""));
            if (t.Rows.Count == 0) return HttpNotFound();
            var r = t.Rows[0];
            return View("Form", new NhaCungCapFormViewModel
            {
                IsEdit = true,
                MaNCC = S(r, "MaNCC"),
                TenNCC = S(r, "TenNCC"),
                DiaChi = S(r, "DiaChi"),
                SoDienThoai = S(r, "SoDienThoai"),
                Email = S(r, "Email")
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Edit(NhaCungCapFormViewModel m)
        {
            m.IsEdit = true;
            if (!ModelState.IsValid) return View("Form", m);

            var err = RunTx((c, tx) =>
            {
                var ps = Fields(m);
                ps.Add(P("@ma", SqlDbType.VarChar, 20, m.MaNCC));
                var n = ExecN(c, tx, "UPDATE dbo.NhaCungCap SET TenNCC = @ten, DiaChi = @dc, SoDienThoai = @sdt, Email = @em WHERE MaNCC = @ma", ps.ToArray());
                return n == 0 ? "Không tìm thấy nhà cung cấp." : null;
            }, null, TrungSdt);

            if (err != null) { ModelState.AddModelError("", err); return View("Form", m); }
            Ok("Đã cập nhật nhà cung cấp " + m.MaNCC + ".");
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Delete(string id)
        {
            var err = RunTx((c, tx) =>
            {
                var n = ExecN(c, tx, "DELETE FROM dbo.NhaCungCap WHERE MaNCC = @id", P("@id", SqlDbType.VarChar, 20, id));
                return n == 0 ? "Không tìm thấy nhà cung cấp." : null;
            }, "Nhà cung cấp đã có phiếu nhập nên không xóa được.");
            if (err != null) Fail(err); else Ok("Đã xóa nhà cung cấp " + id + ".");
            return RedirectToAction("Index");
        }

        private static List<SqlParameter> Fields(NhaCungCapFormViewModel m)
        {
            return new List<SqlParameter>
            {
                P("@ten", SqlDbType.NVarChar, 200, m.TenNCC.Trim()),
                P("@dc", SqlDbType.NVarChar, 300, Text(m.DiaChi)),
                P("@sdt", SqlDbType.VarChar, 20, m.SoDienThoai.Trim()),
                P("@em", SqlDbType.VarChar, 150, Text(m.Email))
            };
        }
    }
}