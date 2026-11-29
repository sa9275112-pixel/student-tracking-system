using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace StudentComplaintTracking.Data
{
    /// <summary>
    /// Makes sure the database exists. On the first start (database missing) it runs
    /// Database\StudentComplaintDB.sql, which creates the tables and the sample data.
    /// When the database already exists nothing is changed, so data is kept between runs.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static void EnsureDatabase()
        {
            using var master = new SqlConnection(DbConfig.MasterConnectionString);
            master.Open();

            using (var check = new SqlCommand("SELECT DB_ID(@name);", master))
            {
                check.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 128).Value = DbConfig.DatabaseName;
                object? existing = check.ExecuteScalar();
                if (existing != null && existing != DBNull.Value)
                    return; // database already there
            }

            string scriptPath = Path.Combine(AppContext.BaseDirectory, "Database", "StudentComplaintDB.sql");
            if (!File.Exists(scriptPath))
                throw new FileNotFoundException("The database script was not found.", scriptPath);

            string script = File.ReadAllText(scriptPath);

            // The script is split on lines that contain only GO (a client-side separator, not T-SQL)
            string[] batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            foreach (string batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch))
                    continue;

                using var command = new SqlCommand(batch, master);
                command.CommandTimeout = 120;
                command.ExecuteNonQuery();
            }
        }
    }
}
