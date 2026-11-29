using Microsoft.Data.SqlClient;

namespace StudentComplaintTracking.Data
{
    /// <summary>Turns database exceptions into short messages a student or admin can understand.</summary>
    public static class DbErrors
    {
        public static string Describe(Exception ex)
        {
            if (ex is SqlException sql)
                return DescribeSql(sql);

            return ex.Message;
        }

        private static string DescribeSql(SqlException ex)
        {
            switch (ex.Number)
            {
                case 2627:
                case 2601:
                    return "A record with the same unique value already exists (duplicate key).";
                case 547:
                    return "The change violates a database rule: a related record is missing or still in use, or a value is not allowed.";
                case 515:
                    return "A required value is missing.";
                case 2628:
                case 8152:
                    return "One of the values is too long for its field.";
                case 241:
                case 245:
                case 8114:
                    return "One of the values has an invalid format.";
                case 208:
                    return "A required table is missing from the database. Run Database\\StudentComplaintDB.sql to create it.";
                case 4060:
                    return "The database '" + DbConfig.DatabaseName + "' does not exist or cannot be opened.";
                case 18456:
                    return "Login to the database server failed.";
                case 1205:
                    return "The database was busy and cancelled the operation. Please try again.";
                case -2:
                    return "The database did not answer in time (timeout). Please try again.";
                case -1:
                case 2:
                case 53:
                case 258:
                case 1231:
                case 10053:
                case 10054:
                case 10060:
                    return "Cannot connect to the database server '" + DbConfig.ConnectionServerHint() + "'. " +
                           "Make sure SQL Server (LocalDB) is installed and running.";
                default:
                    return "A database error occurred (error " + ex.Number + "): " + ex.Message;
            }
        }

        /// <summary>Shows a database error to the user without closing the application.</summary>
        public static void Show(IWin32Window? owner, string whatFailed, Exception ex)
        {
            MessageBox.Show(owner,
                whatFailed + Environment.NewLine + Environment.NewLine + Describe(ex),
                "Database error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
