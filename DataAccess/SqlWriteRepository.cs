using System;
using System.Configuration;
using System.Data;
using System.Data.EntityClient;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

namespace DoAnPTTK_QuanLiNhaThuoc.DataAccess
{
    /// <summary>ADO.NET đọc/ghi có transaction. SqlReadRepository vẫn giữ nguyên cho phần chỉ đọc.</summary>
    public sealed class SqlWriteRepository
    {
        private readonly string _cs;

        public SqlWriteRepository()
        {
            var configured = ConfigurationManager.ConnectionStrings["QuanLyNhaThuocEntities"];
            if (configured == null) throw new ConfigurationErrorsException("Thiếu connection string QuanLyNhaThuocEntities.");
            _cs = new EntityConnectionStringBuilder(configured.ConnectionString).ProviderConnectionString;
        }

        public DataTable Query(string sql, params SqlParameter[] ps)
        {
            var table = new DataTable();
            using (var c = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(sql, c))
            using (var ad = new SqlDataAdapter(cmd))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                ad.Fill(table);
            }
            return table;
        }

        public object Scalar(string sql, params SqlParameter[] ps)
        {
            using (var c = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(sql, c))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                c.Open();
                return cmd.ExecuteScalar();
            }
        }

        public int Execute(string sql, params SqlParameter[] ps)
        {
            using (var c = new SqlConnection(_cs))
            using (var cmd = new SqlCommand(sql, c))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                c.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Chạy nhiều lệnh trong 1 transaction; lỗi thì rollback.</summary>
        public T InTransaction<T>(Func<SqlConnection, SqlTransaction, T> work)
        {
            return InTransaction(IsolationLevel.ReadCommitted, work);
        }

        public T InSerializableTransaction<T>(Func<SqlConnection, SqlTransaction, T> work)
        {
            return InTransaction(IsolationLevel.Serializable, work);
        }

        private T InTransaction<T>(IsolationLevel isolation, Func<SqlConnection, SqlTransaction, T> work)
        {
            using (var c = new SqlConnection(_cs))
            {
                c.Open();
                using (var tx = c.BeginTransaction(isolation))
                {
                    try
                    {
                        var result = work(c, tx);
                        tx.Commit();
                        return result;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch (Exception) { }
                        throw;
                    }
                }
            }
        }

        /// <summary>Gọi stored procedure, trả về cột đầu tiên của dòng đầu tiên (thường là thông báo) hoặc null.</summary>
        public static string CallProc(SqlConnection c, SqlTransaction tx, string name, params SqlParameter[] ps)
        {
            using (var cmd = new SqlCommand(name, c, tx) { CommandType = CommandType.StoredProcedure })
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                using (var r = cmd.ExecuteReader())
                    return r.Read() && r.FieldCount > 0 && !r.IsDBNull(0) ? Convert.ToString(r.GetValue(0)) : null;
            }
        }

        /// <summary>
        /// Sinh mã kế tiếp (vd NCC003 -> NCC004). Tự nhận prefix/độ rộng từ dữ liệu đang có,
        /// bảng rỗng thì dùng defaultPrefix. table/column là hằng số trong code, KHÔNG truyền dữ liệu người dùng vào.
        /// Phải gọi trong transaction (có UPDLOCK) để 2 người không lấy trùng mã.
        /// </summary>
        public static string NextCode(SqlConnection c, SqlTransaction tx, string table, string column, string defaultPrefix)
        {
            string sample;
            using (var cmd = new SqlCommand(
                "SELECT TOP (1) " + column + " FROM dbo." + table + " WITH (UPDLOCK, HOLDLOCK) " +
                "WHERE " + column + " LIKE '[A-Za-z]%[0-9]' ORDER BY LEN(" + column + ") DESC, " + column + " DESC", c, tx))
                sample = cmd.ExecuteScalar() as string;

            var prefix = defaultPrefix;
            var width = 3;
            var m = sample == null ? null : Regex.Match(sample, @"^([A-Za-z_]+)(\d+)$");
            if (m != null && m.Success) { prefix = m.Groups[1].Value; width = m.Groups[2].Value.Length; }

            int max;
            using (var cmd = new SqlCommand(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(" + column + ", @len + 1, 20) AS int)), 0) FROM dbo." + table +
                " WHERE " + column + " LIKE @p + '%'", c, tx))
            {
                cmd.Parameters.AddWithValue("@len", prefix.Length);
                cmd.Parameters.AddWithValue("@p", prefix);
                max = Convert.ToInt32(cmd.ExecuteScalar());
            }
            return prefix + (max + 1).ToString().PadLeft(width, '0');
        }
    }
}
