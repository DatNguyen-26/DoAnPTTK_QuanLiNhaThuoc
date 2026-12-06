using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Data.EntityClient;

namespace DoAnPTTK_QuanLiNhaThuoc.DataAccess
{
    /// <summary>Read-only ADO.NET access to the existing database connection.</summary>
    public sealed class SqlReadRepository
    {
        private readonly string _connectionString;

        public SqlReadRepository()
        {
            var configured = ConfigurationManager.ConnectionStrings["QuanLyNhaThuocEntities"];
            if (configured == null) throw new ConfigurationErrorsException("Thiếu connection string QuanLyNhaThuocEntities.");
            _connectionString = new EntityConnectionStringBuilder(configured.ConnectionString).ProviderConnectionString;
        }

        public DataTable Query(string sql, params SqlParameter[] parameters)
        {
            var table = new DataTable();
            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                if (parameters != null) command.Parameters.AddRange(parameters);
                adapter.Fill(table);
            }
            return table;
        }

        public object Scalar(string sql, params SqlParameter[] parameters)
        {
            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                if (parameters != null) command.Parameters.AddRange(parameters);
                connection.Open();
                return command.ExecuteScalar();
            }
        }
    }
}
