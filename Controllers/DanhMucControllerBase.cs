using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    /// <summary>Hàm dùng chung cho các controller danh mục. Quyền vẫn do AppAuthorize + AccessPolicy lo.</summary>
    public abstract class DanhMucControllerBase : Controller
    {
        protected readonly SqlWriteRepository Db = new SqlWriteRepository();

        protected static SqlParameter P(string name, SqlDbType type, int size, object value) { return SqlHelper.P(name, type, size, value); }
        protected static object Text(string s) { return SqlHelper.Text(s); }
        protected static object Scalar(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps) { return SqlHelper.Scalar(c, tx, sql, ps); }

        protected static int ExecN(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            using (var cmd = SqlHelper.Cmd(c, tx, sql, ps)) return cmd.ExecuteNonQuery();
        }

        protected static int Count(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            return Convert.ToInt32(SqlHelper.Scalar(c, tx, sql, ps));
        }

        protected static SqlParameter Money(string name, decimal v)
        {
            return new SqlParameter(name, SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = v };
        }

        protected static string S(DataRow r, string col)
        {
            return r[col] == DBNull.Value ? null : Convert.ToString(r[col]);
        }

        /// <summary>Tham số LIKE đã escape [ % _ ; null nếu ô tìm kiếm trống.</summary>
        protected static SqlParameter LikeParam(string name, string q)
        {
            object v = DBNull.Value;
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                if (q.Length > 100) q = q.Substring(0, 100);
                v = "%" + q.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
            }
            return new SqlParameter(name, SqlDbType.NVarChar, 400) { Value = v };
        }

        protected static List<SelectListItem> Items(DataTable t, string valueCol, string textCol)
        {
            return t.Rows.Cast<DataRow>()
                .Select(r => new SelectListItem { Value = Convert.ToString(r[valueCol]), Text = Convert.ToString(r[textCol]) })
                .ToList();
        }

        protected void Ok(string message) { TempData["Ok"] = message; }
        protected void Fail(string message) { TempData["Err"] = message; }

        /// <summary>
        /// Chạy trong transaction. work trả về thông báo lỗi nghiệp vụ, hoặc null nếu thành công.
        /// Lỗi SQL: 547 (FK/CHECK) -> fkMessage, 2627/2601 (trùng UNIQUE/PK) -> dupMessage.
        /// </summary>
        protected string RunTx(Func<SqlConnection, SqlTransaction, string> work, string fkMessage = null, string dupMessage = null)
        {
            try { return Db.InTransaction<string>(work); }
            catch (SqlException ex)
            {
                if (ex.Number == 2627 || ex.Number == 2601) return dupMessage ?? "Giá trị bị trùng với bản ghi đã có.";
                if (ex.Number == 547) return fkMessage ?? "Dữ liệu vi phạm ràng buộc hoặc đang được dùng ở nơi khác.";
                return "Không lưu được vào cơ sở dữ liệu. Vui lòng thử lại.";
            }
        }
    }
}