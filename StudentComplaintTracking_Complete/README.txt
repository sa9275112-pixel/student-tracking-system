Student Complaint Tracking System - project notes

HOW TO RUN
1. Open StudentComplaintTracking.sln in Visual Studio 2022.
   Required workloads: ".NET desktop development" and "Data storage and processing"
   (the second one installs SQL Server LocalDB).
2. Press F5. NuGet restores Microsoft.Data.SqlClient automatically.
3. On the first start the application creates the database StudentComplaintDB
   (tables, keys and sample data) by running Database\StudentComplaintDB.sql.
   The data stays in the database between runs.

Target framework: .NET 8 (Windows).
Startup form: LoginForm (Program.cs).

DEMO LOGINS
  Student: S1001 ... S1010      password: student123
  Admin:   admin                password: admin123

DATABASE
- Script: Database\StudentComplaintDB.sql (can also be run by hand in SSMS; it recreates the database).
- Default connection: Server=(localdb)\MSSQLLocalDB;Database=StudentComplaintDB;Integrated Security=True
- Another server: set the environment variable COMPLAINTS_DB_SERVER (for example .\SQLEXPRESS)
  before starting Visual Studio, or COMPLAINTS_DB_CONNECTION with a full connection string.
- All database code is in the Data folder (ADO.NET: SqlConnection, SqlCommand, SqlDataReader,
  SqlDataAdapter, DataTable, BindingSource, parameterized queries, transactions).

NAVIGATION
  Login -> Student Dashboard -> Submit Complaint / My Complaints
  Login -> Admin Login -> Admin Dashboard -> Manage Complaints

See the README.md in the repository root for the full feature list and a test checklist.

MULTITHREADING AND NETWORK (latest version)
  Admin Dashboard -> Reports & Import : parallel report, CSV import, progress and cancel
  Admin Dashboard -> Live Server (TCP): start the help desk server (default port 5050)
  Student Dashboard -> Live Support   : connect to 127.0.0.1 : 5050 (or the server's IP)
  Run the exe several times to have one server and two or more clients.
  WinFormsApp1.exe --server  starts only the server, WinFormsApp1.exe --client only the client.
