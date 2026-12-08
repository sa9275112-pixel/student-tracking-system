using Microsoft.Data.SqlClient;
using StudentComplaintTracking.Data;
using StudentComplaintTracking.Network;

namespace WinFormsApp1
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("An unexpected error occurred: " + e.Exception.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

            string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "";

            if (mode == "--client")
            {
                Application.Run(new ClientForm());
                CloseNetwork();
                return;
            }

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

            if (mode == "--server")
                Application.Run(new ServerForm(standalone: true));
            else
                Application.Run(new LoginForm());

            CloseNetwork();
        }

        private static void CloseNetwork()
        {
            ComplaintServer.Instance.Stop();
            foreach (ClientForm form in Application.OpenForms.OfType<ClientForm>().ToList())
                form.CloseConnection();
        }
    }
}
