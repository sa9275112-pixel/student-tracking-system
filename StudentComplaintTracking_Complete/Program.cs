using Microsoft.Data.SqlClient;
using StudentComplaintTracking.Data;

namespace WinFormsApp1
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // Create the database (tables + sample data) on the first start, then open the Login screen.
            try
            {
                DatabaseInitializer.EnsureDatabase();
            }
            catch (Exception ex) when (ex is SqlException || ex is IOException)
            {
                MessageBox.Show(
                    "The application could not open or create its database." + Environment.NewLine + Environment.NewLine +
                    DbErrors.Describe(ex) + Environment.NewLine + Environment.NewLine +
                    "Install SQL Server LocalDB (Visual Studio \"Data storage and processing\" workload) " +
                    "or set the COMPLAINTS_DB_SERVER environment variable to your SQL Server name " +
                    "(for example .\\SQLEXPRESS). See the README for details.",
                    "Database unavailable",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            Application.Run(new LoginForm());
        }
    }
}
