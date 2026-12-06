using System;
using System.Data;
using System.Data.SqlClient;

namespace DoAnPTTK_QuanLiNhaThuoc.DataAccess
{
    /// <summary>Hàm phụ dùng chung cho các controller kho (tham số, lệnh trong transaction).</summary>
    public static class SqlHelper
    {
        public static SqlParameter P(string name, SqlDbType type, int size, object value)
        {
            return new SqlParameter(name, type, size) { Value = value ?? DBNull.Value };
        }

        public static SqlParameter PInt(string name, int value)
        {
            return new SqlParameter(name, SqlDbType.Int) { Value = value };
        }

        public static object Text(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s.Trim();
        }

        public static SqlCommand Cmd(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            var cmd = new SqlCommand(sql, c, tx);
            if (ps != null) cmd.Parameters.AddRange(ps);
            return cmd;
        }

        public static object Scalar(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            using (var cmd = Cmd(c, tx, sql, ps)) return cmd.ExecuteScalar();
        }

        public static void Exec(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            using (var cmd = Cmd(c, tx, sql, ps)) cmd.ExecuteNonQuery();
        }
    }
}