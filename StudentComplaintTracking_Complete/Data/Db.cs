using System.Data;
using Microsoft.Data.SqlClient;

namespace StudentComplaintTracking.Data
{
    /// <summary>
    /// Small ADO.NET helpers shared by the whole project.
    /// Every method opens its own connection inside a using block, so connections are
    /// always closed and disposed, even when an exception is thrown.
    /// </summary>
    public static class Db
    {
        /// <summary>Creates and opens a connection. The caller must dispose it (use "using").</summary>
        public static SqlConnection OpenConnection()
        {
            var connection = new SqlConnection(DbConfig.ConnectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Builds a typed parameter. A null value is sent as SQL NULL.
        /// The SqlDbType (and size) always match the column the value is compared with or stored in.
        /// </summary>
        public static SqlParameter Param(string name, SqlDbType type, object? value, int size = 0)
        {
            var parameter = size > 0 ? new SqlParameter(name, type, size) : new SqlParameter(name, type);
            parameter.Value = value ?? DBNull.Value;
            return parameter;
        }

        /// <summary>
        /// Disconnected access: runs a SELECT through a SqlDataAdapter and returns a DataTable.
        /// Fill opens the connection, loads all rows into memory and closes the connection again.
        /// </summary>
        public static DataTable GetTable(string sql, params SqlParameter[] parameters)
        {
            using var connection = new SqlConnection(DbConfig.ConnectionString);
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(parameters);
            using var adapter = new SqlDataAdapter(command);

            var table = new DataTable();
            adapter.Fill(table);
            return table;
        }

        /// <summary>Connected access: runs a SELECT that returns one value (COUNT, MAX, AVG ...). Returns null for SQL NULL.</summary>
        public static object? GetScalar(string sql, params SqlParameter[] parameters)
        {
            using var connection = OpenConnection();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(parameters);

            object? result = command.ExecuteScalar();
            return result == DBNull.Value ? null : result;
        }

        /// <summary>
        /// Connected access: runs a SELECT with two columns (text, number) through a SqlDataReader,
        /// e.g. "status, COUNT(*)". Used for the charts and statistics.
        /// </summary>
        public static List<KeyValuePair<string, int>> GetCounts(string sql, params SqlParameter[] parameters)
        {
            var result = new List<KeyValuePair<string, int>>();

            using var connection = OpenConnection();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(parameters);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                string label = reader.IsDBNull(0) ? "(none)" : reader.GetString(0);
                int count = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                result.Add(new KeyValuePair<string, int>(label, count));
            }

            return result;
        }

        /// <summary>Rolls a transaction back. A failing rollback is logged instead of hiding the original error.</summary>
        public static void SafeRollback(SqlTransaction transaction)
        {
            try
            {
                transaction.Rollback();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Rollback failed: " + ex.Message);
            }
        }
    }
}
