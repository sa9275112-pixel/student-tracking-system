# Student Complaint Tracking System

CS312 – Modern Development Tools · Project #10 (تسجيل الشكاوى ومتابعة حالتها)

A Windows Forms desktop app (C#, .NET 8) with a SQL Server database (ADO.NET). Students submit complaints and track their status, and admins review, update and manage them.

The latest version adds:

- **Multithreading / async module:** *Reports & Data Tools*, with a parallel analysis report and bulk CSV import that both show progress and can be cancelled.
- **TCP Client/Server module:** the admin runs the *Live Help Desk Server*; students connect with the *Live Support* client to check complaint status, get their complaint list and message the help desk. They also receive live notifications when an admin changes one of their complaints.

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

## 🚀 Quick reference (build, run, server, client, IP / port)

| Topic | Summary |
|---|---|
| Build / run | Open `StudentComplaintTracking_Complete/StudentComplaintTracking.sln` in Visual Studio 2022 (.NET 8), press **F5** |
| Database setup | Automatic on first start (SQL Server LocalDB, database `StudentComplaintDB`); see *How to open and run* |
| Start the server | Admin login → **Live Server (TCP)** → **Start Server** (or run with `--server`) |
| Connect a client | Student login → **Live Support** → enter server IP and port → **Connect** (or run with `--client`) |
| IP / port | Server: `0.0.0.0` (all interfaces) or `127.0.0.1`, port **5050** by default. Client: server IP (`127.0.0.1` on the same computer), port `5050`. Open the port in Windows Firewall for other computers |
| Multithreading / async | Parallel report and CSV import with `Task.Run`, `Thread`, `async/await`, `IProgress<T>`, cancellation and `lock` (details below) |
| Network features | TCP server with several clients, length-prefixed messages, broadcast, live notifications, logging, graceful shutdown (details below) |

## 🧭 Screens and navigation

```
Login  (checks the Students table)
├── Student ──► Student Dashboard
│                ├── Submit Complaint
│                ├── My Complaints
│                └── Live Support            (TCP client)
└── Admin ────► Admin Login (checks the Admins table) ──► Admin Dashboard
                                                             ├── Manage Complaints
                                                             ├── Reports & Import   (multithreading)
                                                             └── Live Server (TCP)  (TCP server)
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

## ⚙️ Multithreading and asynchronous programming

Open it from **Admin Dashboard → Reports & Import** (`Reports/`).

| Requirement | Where / how |
|---|---|
| Long-running background work | **Generate Report**: loads every complaint with async ADO.NET (`OpenAsync`, `ExecuteReaderAsync`, `ReadAsync`), then analyses them with **4 worker tasks** (`Task.Run`). It counts per category, open/resolved, overdue (open more than 7 days), average resolution time and the most common words (`Reports/ReportBuilder.cs`). **Import CSV**: imports many complaints with **3 parallel workers**; every row is validated and saved in its own transaction (`Reports/CsvImporter.cs`) |
| Creating and starting a `Thread` | **Create Sample CSV** writes a test file on a dedicated `new Thread(...)` with `IsBackground = true` |
| `async` / `await`, `Task`, `Task.Run` | all buttons use `async void` event handlers; the Admin Dashboard statistics load with `Task.Run`; the report is saved with `File.WriteAllTextAsync` |
| Responsive GUI | the window can be moved and other screens used while a job runs; there is no `Thread.Sleep`, `.Wait()` or `.Result` on the UI thread |
| Thread-safe GUI updates | `IProgress<T>` / `Progress<T>` (report and import), `InvokeRequired` + `Invoke` (sample-file progress), `InvokeRequired` + `BeginInvoke` (sample-file finish, server log, client list, client messages). Cross-thread checking is **not** disabled |
| Progress reporting | `ProgressBar` + status label with %: Ready → Processing → In progress → Completed / Cancelled / Failed. The values are the real number of processed rows |
| Cancellation | `CancellationTokenSource`, `Cancel()`, `ThrowIfCancellationRequested()`, `OperationCanceledException`; the buttons are restored and the job can be started again. Closing the window cancels running jobs first |
| Synchronization | `lock` protects the shared report result (category counters, word counts, overdue list), the import's shared "next line" index and counters, the server's connected-client list and its message counters. `Interlocked` is used for the processed counter |
| Exception handling | `try / catch / finally` with separate `OperationCanceledException`, `SqlException`, `IOException`, `InvalidDataException`; no empty catch blocks; the GUI is restored in `finally` |

**Test it:** set *Rows* to 5000 → **Create Sample CSV…** → **Import CSV…** (choose the file) → watch the progress, move the window, press **Cancel**, then import again. The invalid sample rows (unknown student / category) are listed with the reason. Then press **Generate Report**.

## 🌐 Network application (TCP Client/Server)

All network code is in `StudentComplaintTracking_Complete/Network/`.

| File | Purpose |
|---|---|
| `NetHelper.cs` | message framing: every message is `[4-byte length][UTF-8 bytes]`, sent with `WriteAsync` and read with `ReadAsync` (`Encoding.UTF8.GetBytes / GetString`) |
| `ComplaintServer.cs` | `TcpListener` server: `Start()`, `AcceptTcpClientAsync()`, one `Task` per client, connected-client list protected by `lock`, `SemaphoreSlim` per client so concurrent sends never mix bytes, broadcast, notifications, `Stop()` |
| `ServerForm.cs` | server window (admin) |
| `ClientForm.cs` | client window (student): `TcpClient`, `ConnectAsync()`, `GetStream()`, asynchronous receive loop |
| `Data/ComplaintQueries.cs` | async database queries used by the server |

### Protocol (text messages `TYPE|data`)

| Client → Server | Server → Client |
|---|---|
| `HELLO|S1001` identify (checked in the Students table) | `WELCOME|Ahmed Hassan` or `ERROR|...` |
| `STATUS|C005` status of one of my complaints | `STATUS|C005 "..." is In Progress ... Response: ...` |
| `LIST|` my complaints | `LIST|` rows (shown in a DataGridView) |
| `MSG|text` message to the help desk | `ACK|Your message was received ... at 14:05:12` |
| `BYE|` disconnect | `NOTIFY|` (admin saved a change in Manage Complaints), `BROADCAST|` (announcement), `ADMIN|` (direct reply), `SHUTDOWN|` (server stopping) |

### Start the server

1. Run the app → **Admin** → `admin` / `admin123` → **Live Server (TCP)**.
2. Address: *All network interfaces (0.0.0.0)*, or *Localhost only (127.0.0.1)*. Port: **5050** (default).
3. Press **Start Server**. The window shows this computer's IP addresses. Closing the window only hides it, so the server keeps running while you use the other admin screens, and the sidebar shows the server state. **Stop Server** (or logging out) stops it and disconnects all clients.

### Connect a client

1. Start a **second instance** of the app: in Visual Studio right-click the project → *Debug → Start New Instance*, or run `bin\Debug\net8.0-windows\WinFormsApp1.exe` again.
2. Log in as a student (e.g. `S1001` / `student123`) → **Live Support**.
3. Server IP: `127.0.0.1` (same computer) or the server's IP shown in the server window (another computer on the same network; allow the port in Windows Firewall). Port: `5050`. Press **Connect**.
4. Start a third instance and log in as `S1002` for a second simultaneous client.

### Separate Server / Client applications

The same project can also start directly as the server or as the client (launch profiles in `Properties/launchSettings.json`; choose them from the green ▶ button's drop-down in Visual Studio):

```
WinFormsApp1.exe --server     Live Help Desk Server only
WinFormsApp1.exe --client     Live Support client only (type the student ID; this computer needs no database)
```

| Requirement | Where / how |
|---|---|
| Multi-client | every accepted client runs in its own `Task`; the grid lists each client (ID, student, endpoint, time, message count); a client that disconnects is removed and the others keep working |
| Bidirectional, continuous | one connection per session; the client and the server both run asynchronous receive loops; status / list / message requests and pushed notifications all use the same connection |
| Disconnection detection | `ReadAsync` returning 0 = remote side closed; `IOException` = connection lost; the server sends `SHUTDOWN` before stopping |
| Logging | Server Started / Listening / Stopped, Client Connected / Disconnected, every message received, sent, broadcast, and errors, plus message counters. The client shows a timestamped history |
| Validation | empty server address, invalid port, invalid student ID, invalid complaint code, empty message, sending while not connected, starting a running server, connecting twice, port already in use. Buttons are enabled/disabled by connection state |
| Errors | `SocketException` (server not running, wrong address/port, port in use), `IOException`, `OperationCanceledException` (5-second connect timeout), `ObjectDisposedException`; the GUI and connection state are restored |
| Graceful shutdown | `CancellationTokenSource` stops receive / accept loops, `TcpListener.Stop()`, `TcpClient.Close()`; closing the app stops the server and closes client connections |

### Network test checklist

1. Start the server on port 5050 → log shows *Server started* and *Server listening*.
2. Start the server again in another instance on 5050 → *port already in use* message.
3. Connect two students (S1001, S1002) → both appear in *Connected Clients*.
4. Client: **Get My Complaints**, click a row → **Check Status**; send a message → confirmation appears.
5. Server: write an announcement → **Broadcast** → both clients receive it. Select one client → **Reply to Selected Student**.
6. Admin: **Manage Complaints** → change a complaint of S1001 → *Save Changes* → S1001's client shows a NOTIFICATION and refreshes its list.
7. Disconnect / close one client → the other keeps working.
8. **Stop Server** → clients show *The server was stopped*. Start again → clients reconnect.
9. Connect to a wrong port or IP → a clear error, no crash.

## 📁 Repository structure

```
StudentComplaintTracking_Complete/   ← the final project (open this)
├── StudentComplaintTracking.sln
├── WinFormsApp1.csproj
├── Program.cs                       entry point (creates the database if needed, opens LoginForm; --server / --client)
├── Database/
│   └── StudentComplaintDB.sql       tables, keys, constraints and sample data
├── Data/                            ADO.NET database module
│   ├── DbConfig.cs                  connection string
│   ├── Db.cs                        connection, DataTable (adapter), scalar and reader helpers
│   ├── DbErrors.cs                  SqlException → user message
│   ├── DatabaseInitializer.cs       creates the database on first start
│   ├── AuthService.cs               student / admin login checks
│   ├── Session.cs                   logged-in user
│   ├── ComplaintRepository.cs       CRUD, search/filter, transactions, statistics
│   └── ComplaintQueries.cs          async queries (network server and report)
├── Network/                         TCP module
│   ├── NetHelper.cs                 message framing (length prefix + UTF-8)
│   ├── ComplaintServer.cs           TcpListener server, client list, broadcast, notifications
│   ├── ServerForm.*                 server window
│   └── ClientForm.*                 client window
├── Reports/                         multithreading module
│   ├── ReportBuilder.cs             parallel report (Task.Run workers + lock)
│   ├── CsvImporter.cs               parallel CSV import + sample file writer
│   └── ReportCenterForm.*           Reports & Data Tools window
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

## Documentation

The project documentation (introduction, problem definition, proposed solution, GUI, events, visualizations, database design, networking and threads) is in `StudentComplaintTracking_Complete/Documentation/` as `Documentation.pdf` and `Documentation.docx`.
