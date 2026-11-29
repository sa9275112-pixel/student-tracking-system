using Microsoft.Data.SqlClient;

namespace StudentComplaintTracking.Data
{
    /// <summary>
    /// Connection settings for the project database.
    ///
    /// By default the app uses SQL Server LocalDB (installed with Visual Studio):
    ///     Server=(localdb)\MSSQLLocalDB;Database=StudentComplaintDB;Integrated Security=True
    ///
    /// To use another server, set one of these environment variables before starting the app:
    ///     COMPLAINTS_DB_SERVER      server name only, e.g.  .\SQLEXPRESS
    ///     COMPLAINTS_DB_CONNECTION  a full connection string (the database name is forced to StudentComplaintDB)
    /// </summary>
    public static class DbConfig
    {
        public const string DatabaseName = "StudentComplaintDB";
        private const string DefaultServer = @"(localdb)\MSSQLLocalDB";

        /// <summary>Connection string for the project database.</summary>
        public static string ConnectionString => Build(DatabaseName);

        /// <summary>Connection string for the server's master database (used to create the project database).</summary>
        public static string MasterConnectionString => Build("master");

        /// <summary>Server name currently in use (shown in connection error messages).</summary>
        public static string ConnectionServerHint() => new SqlConnectionStringBuilder(ConnectionString).DataSource;

        private static string Build(string database)
        {
            SqlConnectionStringBuilder builder;

            string? full = Environment.GetEnvironmentVariable("COMPLAINTS_DB_CONNECTION");
            if (!string.IsNullOrWhiteSpace(full))
            {
                builder = new SqlConnectionStringBuilder(full);
            }
            else
            {
                string? server = Environment.GetEnvironmentVariable("COMPLAINTS_DB_SERVER");
                builder = new SqlConnectionStringBuilder
                {
                    DataSource = string.IsNullOrWhiteSpace(server) ? DefaultServer : server,
                    IntegratedSecurity = true
                };
            }

            builder.InitialCatalog = database;
            builder.Encrypt = SqlConnectionEncryptOption.Optional;
            builder.TrustServerCertificate = true;
            builder.ConnectTimeout = 30; // LocalDB may need a few seconds to start the first time
            return builder.ConnectionString;
        }
    }
}
