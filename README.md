# Student Complaint Tracking System

CS312 – Modern Development Tools · Project #10 (تسجيل الشكاوى ومتابعة حالتها)

A Windows Forms desktop app (C#, .NET 8) with a SQL Server database (ADO.NET). Students submit complaints and track their status, and admins review, update and manage them.

## ▶️ How to open and run

1. Install **Visual Studio 2022** with the **.NET desktop development** workload and the **Data storage and processing** workload (it installs **SQL Server LocalDB**).
2. Open the folder **`StudentComplaintTracking_Complete`**.
3. Double-click **`StudentComplaintTracking.sln`** inside it.
4. Press **F5**. NuGet restores `Microsoft.Data.SqlClient` automatically.
5. On the **first start the app creates the database `StudentComplaintDB`** (tables, keys and sample data) by running `Database/StudentComplaintDB.sql`. Nothing else to set up. The data is kept between runs.

> ⚠️ Open the `.sln` inside `StudentComplaintTracking_Complete`. The `archive/` folder holds older versions and is not the final project.

### Demo logins (sample data)

| Role | ID / Username | Password |
|---|---|---|
| Student | `S1001` … `S1010` (for example `S1001` = Ahmed Hassan) | `student123` |
| Admin | `admin` | `admin123` |

### Using a different SQL Server

The default connection is `Server=(localdb)\MSSQLLocalDB;Database=StudentComplaintDB;Integrated Security=True`. To use another server (for example SQL Express) set an environment variable **before** starting Visual Studio:

| Variable | Example |
|---|---|
| `COMPLAINTS_DB_SERVER` | `.\SQLEXPRESS` |
| `COMPLAINTS_DB_CONNECTION` | a full connection string (the database name is always `StudentComplaintDB`) |

You can also run `StudentComplaintTracking_Complete/Database/StudentComplaintDB.sql` by hand in SSMS / Azure Data Studio. Running it again recreates the database with the original sample data.

## 🧭 Screens and navigation

```
Login  (checks the Students table)
├── Student ──► Student Dashboard
│                ├── Submit Complaint
│                └── My Complaints
└── Admin ────► Admin Login (checks the Admins table) ──► Admin Dashboard
                                                             └── Manage Complaints
```

## 🗄️ Database design

Database **`StudentComplaintDB`** (script: `StudentComplaintTracking_Complete/Database/StudentComplaintDB.sql`).

```
Students ─┐
          ├──< Complaints >── Categories
Departments ┘        │
                     └──< ComplaintHistory
Admins (login only)
```

| Table | Purpose | Keys |
|---|---|---|
| `Students` | student accounts (`StudentId`, name, e-mail, SHA-256 password hash) | PK `StudentId`, unique e-mail |
| `Admins` | admin accounts | PK `AdminId`, unique `Username` |
| `Categories` | Academic, Administrative, Facilities … | PK `CategoryId`, unique name |
| `Departments` | offices a complaint can be assigned to | PK `DepartmentId`, unique name |
| `Complaints` | the complaints (title, description, priority, status, dates, attachment path) | PK `ComplaintId`; FK → `Students`, `Categories`, `Departments` (nullable = unassigned); CHECK on `Priority` and `Status` |
| `ComplaintHistory` | one row per status change / admin response | PK `HistoryId`; FK → `Complaints` |

The script also inserts sample data: 10 students, 1 admin, 7 categories, 5 departments, 14 complaints and their history.

## ✅ Database module (ADO.NET)

All database code is in `StudentComplaintTracking_Complete/Data/`.

| Requirement | Where |
|---|---|
| Connection string, `SqlConnection`, `using`, connection errors | `DbConfig.cs`, `Db.cs`, `DbErrors.cs` |
| Database created on first start | `DatabaseInitializer.cs` |
| `ExecuteReader` (several rows) | `Db.GetCounts` (charts), `AuthService` (login) |
| `ExecuteScalar` (one value) | `ComplaintRepository.CountAll`, `MostFrequentCategory`, `AverageResolutionDays` (handles SQL `NULL`) |
| `ExecuteNonQuery` + affected rows | `ComplaintRepository.Update`, `Delete` (the number of rows is checked and shown) |
| **CRUD** | Create: Submit Complaint · Read: all lists · Update: Manage Complaints → *Save Changes* · Delete: Manage Complaints → *Delete Complaint* |
| Parameterized commands | every query uses typed `SqlParameter`s (`Db.Param`), including the search box |
| Search + filtering | Manage Complaints: text search (ID, title, student) + Status / Category / Priority filters, all executed in SQL |
| `DataTable` / `SqlDataAdapter.Fill` (disconnected) | `Db.GetTable` and every list in `ComplaintRepository` |
| Data binding | `DataTable` → `BindingSource` → `DataGridView` (Manage Complaints, Admin Dashboard, Student Dashboard); the Category list in Submit Complaint is bound to the `Categories` table |
| DataGridView: select → edit → update | selecting a row loads its values into the Update panel |
| Refresh after changes | the screens reload from the database after Insert / Update / Delete and every time they are shown |
| Input validation | empty fields, minimum/maximum lengths, ID format, required response for Resolved / Rejected, missing selection, attachment file check |
| Exception handling | `try / catch (SqlException)` with friendly messages (duplicate key, constraint, missing table, connection, timeout) in `DbErrors`; no empty `catch` blocks |
| **Transactions** | `BeginTransaction / Commit / Rollback` in `ComplaintRepository`: **Insert** (complaint + first history row), **Update** (complaint + history row), **Delete** (history rows + complaint). If a step fails, everything is rolled back |
| Reports / statistics / charts | Admin Dashboard: summary cards, donut chart (by status), bar chart (by category), average resolution time and most frequent category, **Ctrl+P** print preview. Student Dashboard: counts and "% resolved" ring. All numbers come from SQL (`GROUP BY`, `COUNT`, `AVG`) |

### Quick test checklist

1. Start the app → the database is created and the Login screen opens.
2. Log in as `S1001` / `student123` → the dashboard shows that student's counts and complaints.
3. **Submit Complaint** → fill the form → *Submit* → the complaint appears in **My Complaints** and the dashboard counters change.
4. Submit with an empty title, a very short description or a missing category → a clear message is shown and nothing is saved.
5. Log out → **Admin** → `admin` / `admin123` → the dashboard charts and cards show the new complaint.
6. **Manage Complaints** → search by text, filter by Status / Category / Priority, press *Clear*.
7. Select a complaint → change status / department / priority and write a response → *Save Changes* → the grid refreshes; log in as that student and the response is shown in **My Complaints**.
8. Select a complaint → *Delete Complaint* → confirm → it disappears from every screen.
9. Close and reopen the app → all changes are still there.
10. Stop SQL Server (or set a wrong `COMPLAINTS_DB_SERVER`) → the app shows a connection message instead of crashing.

## ✅ Windows Forms Controls & Event Handling

Labels, TextBoxes, Buttons, ComboBoxes, CheckBox, LinkLabel, DataGridViews, Panels and TableLayoutPanels, with Click, SelectionChanged, TextChanged, SelectedIndexChanged, Paint, Resize, VisibleChanged and KeyDown events. These handle navigation between all screens, form validation, the file browser, filters, search and selecting a complaint to update.

## 🎨 GDI+ / Graphics / Visualization

All custom drawing is in `GdiHelpers.cs` (shared) plus a `SetupGraphics()` method in each screen.

| Screen | GDI+ features |
|---|---|
| Admin Dashboard | Donut chart (complaints by status), bar chart (by category), summary cards, colored Status/Priority badges, **Ctrl+P** print preview |
| Manage Complaints | Status/Priority badges, status marker on the selected complaint, **Ctrl+P** print preview |
| Student Dashboard | Gradient sidebar, card icons and accents, "% resolved" progress ring, status badges |
| My Complaints | Status tracker on each card (Submitted → Pending → In Progress → Resolved), status-colored card edge, priority badge |
| Submit Complaint | Card shadow, red outline on missing required fields, colored dots in the Priority list |
| Login / Admin Login | Gradient header and background, card shadow, selected-role underline |

**Techniques used:** `Paint` event and `Graphics`, `Invalidate()` redraws, `SolidBrush`, `LinearGradientBrush`, `Pen` (dash styles, round caps), `FillPie`, `DrawArc`, `FillEllipse`, `DrawLine(s)`, `FillRectangle`, `DrawString`, `GraphicsPath` (rounded shapes), owner-drawn controls (`CellPainting`, `DrawItem`), double buffering, and printing with `PrintDocument` + `PrintPreviewDialog`.

## 📁 Repository structure

```
StudentComplaintTracking_Complete/   ← the final project (open this)
├── StudentComplaintTracking.sln
├── WinFormsApp1.csproj
├── Program.cs                       entry point (creates the database if needed, opens LoginForm)
├── Database/
│   └── StudentComplaintDB.sql       tables, keys, constraints and sample data
├── Data/                            ADO.NET database module
│   ├── DbConfig.cs                  connection string
│   ├── Db.cs                        connection, DataTable (adapter), scalar and reader helpers
│   ├── DbErrors.cs                  SqlException → user message
│   ├── DatabaseInitializer.cs       creates the database on first start
│   ├── AuthService.cs               student / admin login checks
│   ├── Session.cs                   logged-in user
│   └── ComplaintRepository.cs       CRUD, search/filter, transactions, statistics
├── GdiHelpers.cs                    shared GDI+ drawing (charts, badges, tracker, printing)
├── studentcomplaint.*               Login screen
├── AdminLoginForm.*                 Admin login
├── StudentDashboard.*               Student dashboard
├── SubmitComplaintForm.*            Submit a complaint
├── MyComplaints.*                   Student's complaints
├── ManageComplaintsForm.*           Admin: manage complaints
├── forms1/AdminDashboardForm.*      Admin dashboard
├── Properties/, Resources/          resources and images
└── README.txt                       project notes

archive/                             older versions, kept for reference
```
