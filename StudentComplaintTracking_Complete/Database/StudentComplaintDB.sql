/* =====================================================================
   Student Complaint Tracking System - database script (SQL Server)
   CS312 - ADO.NET & Complete Database-Driven Application

   Creates the database StudentComplaintDB with all tables, keys,
   constraints and sample data.

   The application runs this script automatically on first start when
   the database does not exist yet (see Data/DatabaseInitializer.cs).
   You can also run it by hand in SSMS / Azure Data Studio / sqlcmd.
   Running it again recreates the database from scratch.

   Demo logins (sample data)
     Student : S1001 ... S1010   password: student123
     Admin   : admin             password: admin123
   ===================================================================== */

IF DB_ID(N'StudentComplaintDB') IS NOT NULL
BEGIN
    ALTER DATABASE StudentComplaintDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE StudentComplaintDB;
END
GO

CREATE DATABASE StudentComplaintDB;
GO

USE StudentComplaintDB;
GO

/* ---------------------------------------------------------------------
   Tables
   --------------------------------------------------------------------- */

CREATE TABLE dbo.Students
(
    StudentId     NVARCHAR(20)  NOT NULL,
    FullName      NVARCHAR(100) NOT NULL,
    Email         NVARCHAR(120) NOT NULL,
    PasswordHash  CHAR(64)      NOT NULL,          -- SHA-256, lower-case hex
    CreatedAt     DATETIME2(0)  NOT NULL CONSTRAINT DF_Students_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Students       PRIMARY KEY (StudentId),
    CONSTRAINT UQ_Students_Email UNIQUE (Email)
);
GO

CREATE TABLE dbo.Admins
(
    AdminId       INT IDENTITY(1,1) NOT NULL,
    Username      NVARCHAR(50)  NOT NULL,
    FullName      NVARCHAR(100) NOT NULL,
    PasswordHash  CHAR(64)      NOT NULL,          -- SHA-256, lower-case hex
    CONSTRAINT PK_Admins          PRIMARY KEY (AdminId),
    CONSTRAINT UQ_Admins_Username UNIQUE (Username)
);
GO

CREATE TABLE dbo.Categories
(
    CategoryId    INT IDENTITY(1,1) NOT NULL,
    Name          NVARCHAR(50)  NOT NULL,
    CONSTRAINT PK_Categories      PRIMARY KEY (CategoryId),
    CONSTRAINT UQ_Categories_Name UNIQUE (Name)
);
GO

CREATE TABLE dbo.Departments
(
    DepartmentId  INT IDENTITY(1,1) NOT NULL,
    Name          NVARCHAR(60)  NOT NULL,
    CONSTRAINT PK_Departments       PRIMARY KEY (DepartmentId),
    CONSTRAINT UQ_Departments_Name  UNIQUE (Name)
);
GO

CREATE TABLE dbo.Complaints
(
    ComplaintId          INT IDENTITY(1,1) NOT NULL,
    StudentId            NVARCHAR(20)  NOT NULL,
    CategoryId           INT           NOT NULL,
    Title                NVARCHAR(100) NOT NULL,
    Description          NVARCHAR(2000) NOT NULL,
    Priority             NVARCHAR(10)  NOT NULL,
    Status               NVARCHAR(20)  NOT NULL CONSTRAINT DF_Complaints_Status DEFAULT N'New',
    AssignedDepartmentId INT           NULL,       -- NULL = unassigned
    AttachmentPath       NVARCHAR(260) NULL,
    SubmittedAt          DATETIME2(0)  NOT NULL CONSTRAINT DF_Complaints_SubmittedAt DEFAULT SYSDATETIME(),
    UpdatedAt            DATETIME2(0)  NULL,
    -- Display code such as C001 (used by the screens and by the search box)
    Code AS (N'C' + CASE WHEN ComplaintId < 1000
                         THEN RIGHT(N'000' + CAST(ComplaintId AS NVARCHAR(10)), 3)
                         ELSE CAST(ComplaintId AS NVARCHAR(10)) END),
    CONSTRAINT PK_Complaints PRIMARY KEY (ComplaintId),
    CONSTRAINT FK_Complaints_Students    FOREIGN KEY (StudentId)  REFERENCES dbo.Students(StudentId),
    CONSTRAINT FK_Complaints_Categories  FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(CategoryId),
    CONSTRAINT FK_Complaints_Departments FOREIGN KEY (AssignedDepartmentId) REFERENCES dbo.Departments(DepartmentId),
    CONSTRAINT CK_Complaints_Priority CHECK (Priority IN (N'Low', N'Medium', N'High', N'Urgent')),
    CONSTRAINT CK_Complaints_Status   CHECK (Status   IN (N'New', N'Under Review', N'In Progress', N'Resolved', N'Rejected', N'Closed')),
    CONSTRAINT CK_Complaints_Title    CHECK (LEN(LTRIM(RTRIM(Title))) > 0)
);
GO

-- One row for every status change / admin response (written together with
-- the complaint update inside one transaction).
CREATE TABLE dbo.ComplaintHistory
(
    HistoryId     INT IDENTITY(1,1) NOT NULL,
    ComplaintId   INT           NOT NULL,
    OldStatus     NVARCHAR(20)  NULL,              -- NULL for the first entry
    NewStatus     NVARCHAR(20)  NOT NULL,
    Response      NVARCHAR(500) NULL,
    StudentNotified BIT         NOT NULL CONSTRAINT DF_History_Notified DEFAULT 0,
    ChangedBy     NVARCHAR(100) NOT NULL,
    ChangedAt     DATETIME2(0)  NOT NULL CONSTRAINT DF_History_ChangedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_ComplaintHistory PRIMARY KEY (HistoryId),
    CONSTRAINT FK_History_Complaints FOREIGN KEY (ComplaintId) REFERENCES dbo.Complaints(ComplaintId)
);
GO

CREATE INDEX IX_Complaints_StudentId ON dbo.Complaints(StudentId);
CREATE INDEX IX_Complaints_Status    ON dbo.Complaints(Status);
CREATE INDEX IX_History_ComplaintId  ON dbo.ComplaintHistory(ComplaintId, ChangedAt);
GO

/* ---------------------------------------------------------------------
   Sample data
   Password hashes: SHA-256 of the plain text (see demo logins above).
   --------------------------------------------------------------------- */

DECLARE @studentPwd CHAR(64) = LOWER(CONVERT(CHAR(64), HASHBYTES('SHA2_256', 'student123'), 2));
DECLARE @adminPwd   CHAR(64) = LOWER(CONVERT(CHAR(64), HASHBYTES('SHA2_256', 'admin123'),   2));

INSERT INTO dbo.Students (StudentId, FullName, Email, PasswordHash) VALUES
(N'S1001', N'Ahmed Hassan',   N'ahmed.hassan@student.edu',   @studentPwd),
(N'S1002', N'Mariam Adel',    N'mariam.adel@student.edu',    @studentPwd),
(N'S1003', N'Omar Khaled',    N'omar.khaled@student.edu',    @studentPwd),
(N'S1004', N'Nour Ibrahim',   N'nour.ibrahim@student.edu',   @studentPwd),
(N'S1005', N'Youssef Ali',    N'youssef.ali@student.edu',    @studentPwd),
(N'S1006', N'Salma Mostafa',  N'salma.mostafa@student.edu',  @studentPwd),
(N'S1007', N'Karim Fathy',    N'karim.fathy@student.edu',    @studentPwd),
(N'S1008', N'Hana Samir',     N'hana.samir@student.edu',     @studentPwd),
(N'S1009', N'Mohamed Tarek',  N'mohamed.tarek@student.edu',  @studentPwd),
(N'S1010', N'Farida Sherif',  N'farida.sherif@student.edu',  @studentPwd);

INSERT INTO dbo.Admins (Username, FullName, PasswordHash) VALUES
(N'admin', N'System Administrator', @adminPwd);

INSERT INTO dbo.Categories (Name) VALUES
(N'Academic'), (N'Administrative'), (N'Facilities'), (N'Financial'),
(N'IT Services'), (N'Student Affairs'), (N'Other');

INSERT INTO dbo.Departments (Name) VALUES
(N'IT Support Team'), (N'Academic Affairs'), (N'Facilities Office'),
(N'Finance Office'),  (N'Student Affairs');
GO

-- Complaints (inserted in this order so that the codes are C001 ... C014)
INSERT INTO dbo.Complaints
    (StudentId, CategoryId, Title, Description, Priority, Status, AssignedDepartmentId, SubmittedAt)
SELECT v.StudentId, c.CategoryId, v.Title, v.Description, v.Priority, v.Status, d.DepartmentId, v.SubmittedAt
FROM (VALUES
 (N'S1010', N'IT Services',     N'Internet Problem',                      N'The internet keeps disconnecting in the library.',                         N'High',   N'New',          NULL,               '2026-10-25T09:15:00'),
 (N'S1009', N'Academic',        N'Course Registration',                   N'I could not register for CS312 because the system showed an error.',      N'Medium', N'Resolved',     N'Academic Affairs','2026-10-26T11:00:00'),
 (N'S1008', N'Academic',        N'Lecture schedule clash',                N'Two of my required lectures are scheduled at the same time on Sunday.',    N'Medium', N'Closed',       N'Academic Affairs','2026-10-27T08:30:00'),
 (N'S1007', N'Other',           N'Library late fee dispute',              N'I was charged a late fee although I returned the book on time.',           N'Low',    N'Rejected',     N'Student Affairs', '2026-10-27T13:45:00'),
 (N'S1006', N'Administrative',  N'Student ID card not issued',            N'I applied for my student ID card two months ago and have not received it.',N'Low',    N'Resolved',     N'Student Affairs', '2026-10-28T10:20:00'),
 (N'S1005', N'Academic',        N'Course registration error',             N'My registered courses disappeared from the portal after payment.',        N'Medium', N'Resolved',     N'Academic Affairs','2026-10-30T12:10:00'),
 (N'S1004', N'Financial',       N'Tuition fee charged twice',             N'The tuition fee for this semester was deducted twice from my account.',    N'High',   N'In Progress',  N'Finance Office',  '2026-10-31T09:00:00'),
 (N'S1003', N'Facilities',      N'Broken air conditioner in Lab 4',       N'The air conditioner in Lab 4 has not worked for a week.',                  N'Medium', N'In Progress',  N'Facilities Office','2026-11-01T14:30:00'),
 (N'S1002', N'Academic',        N'Wrong grade recorded for CS312',        N'My midterm grade in CS312 is lower than the grade on my exam paper.',      N'Urgent', N'Under Review', N'Academic Affairs','2026-11-02T10:05:00'),
 (N'S1001', N'IT Services',     N'Wi-Fi not working in Building B',       N'There is no Wi-Fi signal on the second floor of Building B.',              N'High',   N'New',          NULL,               '2026-11-03T08:45:00'),
 (N'S1001', N'IT Services',     N'Internet Connection Problem',           N'Internet keeps disconnecting during lectures.',                            N'High',   N'Under Review', N'IT Support Team', '2026-11-01T09:30:00'),
 (N'S1001', N'Academic',        N'Course Registration Issue',             N'Unable to register for required courses.',                                 N'Medium', N'Resolved',     N'Academic Affairs','2026-10-30T09:00:00'),
 (N'S1001', N'Administrative',  N'Student ID Issue',                      N'My student ID card shows the wrong department.',                          N'Low',    N'In Progress',  N'Student Affairs', '2026-10-28T12:00:00'),
 (N'S1001', N'Academic',        N'Lecture Schedule',                      N'The published lecture schedule differs from the one on the portal.',       N'Low',    N'Resolved',     N'Academic Affairs','2026-10-25T15:00:00')
) AS v(StudentId, CategoryName, Title, Description, Priority, Status, DepartmentName, SubmittedAt)
JOIN dbo.Categories  c ON c.Name = v.CategoryName
LEFT JOIN dbo.Departments d ON d.Name = v.DepartmentName
ORDER BY v.SubmittedAt;
GO

-- History: first entry for every complaint (submission) ...
INSERT INTO dbo.ComplaintHistory (ComplaintId, OldStatus, NewStatus, Response, StudentNotified, ChangedBy, ChangedAt)
SELECT ComplaintId, NULL, N'New', N'Complaint submitted.', 0, N'System', SubmittedAt
FROM dbo.Complaints;

-- ... and one entry for every complaint that already moved past "New".
INSERT INTO dbo.ComplaintHistory (ComplaintId, OldStatus, NewStatus, Response, StudentNotified, ChangedBy, ChangedAt)
SELECT ComplaintId, N'New', Status,
       CASE Status
            WHEN N'Under Review' THEN N'We received your complaint and it is being reviewed.'
            WHEN N'In Progress'  THEN N'The responsible office is working on your complaint.'
            WHEN N'Resolved'     THEN N'The issue has been reviewed and resolved.'
            WHEN N'Rejected'     THEN N'The complaint was reviewed and could not be accepted.'
            WHEN N'Closed'       THEN N'The complaint has been closed.'
       END,
       1, N'System Administrator', DATEADD(DAY, 2, SubmittedAt)
FROM dbo.Complaints
WHERE Status <> N'New';

UPDATE dbo.Complaints SET UpdatedAt = DATEADD(DAY, 2, SubmittedAt) WHERE Status <> N'New';
GO
