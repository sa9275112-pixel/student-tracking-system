using System.Data;
using Microsoft.Data.SqlClient;

namespace StudentComplaintTracking.Data
{
    /// <summary>
    /// All database operations for complaints.
    /// Every value that comes from the user goes through a typed SqlParameter (never string concatenation).
    /// </summary>
    public static class ComplaintRepository
    {
        // ───────────────────────── Lookups ─────────────────────────

        public static DataTable GetCategories() =>
            Db.GetTable("SELECT CategoryId, Name FROM dbo.Categories ORDER BY Name;");

        public static DataTable GetDepartments() =>
            Db.GetTable("SELECT DepartmentId, Name FROM dbo.Departments ORDER BY Name;");

        // ───────────────────────── READ / SEARCH / FILTER ─────────────────────────

        /// <summary>
        /// Admin list: search text plus Status / Category / Priority filters. Pass null for "no filter".
        /// Returns a disconnected DataTable (SqlDataAdapter.Fill) that is bound to the grid.
        /// </summary>
        public static DataTable Search(string? searchText, string? status, string? category, string? priority, int top = int.MaxValue)
        {
            const string sql = @"
SELECT TOP (@top)
       c.ComplaintId,
       c.Code,
       c.Title,
       s.FullName                       AS StudentName,
       cat.Name                         AS Category,
       c.Status,
       c.Priority,
       ISNULL(d.Name, N'Unassigned')    AS AssignedTo,
       c.SubmittedAt
FROM dbo.Complaints c
JOIN dbo.Students   s   ON s.StudentId   = c.StudentId
JOIN dbo.Categories cat ON cat.CategoryId = c.CategoryId
LEFT JOIN dbo.Departments d ON d.DepartmentId = c.AssignedDepartmentId
WHERE (@pattern  IS NULL OR c.Code      LIKE @pattern
                         OR c.Title     LIKE @pattern
                         OR s.FullName  LIKE @pattern
                         OR s.StudentId LIKE @pattern)
  AND (@status   IS NULL OR c.Status   = @status)
  AND (@category IS NULL OR cat.Name   = @category)
  AND (@priority IS NULL OR c.Priority = @priority)
ORDER BY c.SubmittedAt DESC, c.ComplaintId DESC;";

            return Db.GetTable(sql,
                Db.Param("@top", SqlDbType.Int, top),
                Db.Param("@pattern", SqlDbType.NVarChar, LikePattern(searchText), 130),
                Db.Param("@status", SqlDbType.NVarChar, NullIfEmpty(status), 20),
                Db.Param("@category", SqlDbType.NVarChar, NullIfEmpty(category), 50),
                Db.Param("@priority", SqlDbType.NVarChar, NullIfEmpty(priority), 10));
        }

        /// <summary>The complaints of one student (newest first), with the latest response sent to the student.</summary>
        public static DataTable GetForStudent(string studentId, int top = int.MaxValue)
        {
            const string sql = @"
SELECT TOP (@top)
       c.ComplaintId,
       c.Code,
       c.Title,
       c.Description,
       cat.Name  AS Category,
       c.Status,
       c.Priority,
       c.SubmittedAt,
       (SELECT TOP (1) h.Response
          FROM dbo.ComplaintHistory h
         WHERE h.ComplaintId = c.ComplaintId
           AND h.StudentNotified = 1
           AND h.Response IS NOT NULL
         ORDER BY h.ChangedAt DESC, h.HistoryId DESC) AS LastResponse
FROM dbo.Complaints c
JOIN dbo.Categories cat ON cat.CategoryId = c.CategoryId
WHERE c.StudentId = @studentId
ORDER BY c.SubmittedAt DESC, c.ComplaintId DESC;";

            return Db.GetTable(sql,
                Db.Param("@top", SqlDbType.Int, top),
                Db.Param("@studentId", SqlDbType.NVarChar, studentId, 20));
        }

        // ───────────────────────── CREATE (transaction) ─────────────────────────

        /// <summary>
        /// Saves a new complaint and its first history entry in ONE transaction:
        /// both commands succeed -> Commit, any failure -> Rollback (nothing is saved).
        /// Returns the new complaint id.
        /// </summary>
        public static int Insert(string studentId, int categoryId, string title, string description,
                                 string priority, string? attachmentPath)
        {
            using var connection = Db.OpenConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                int newId;

                const string insertComplaint = @"
INSERT INTO dbo.Complaints (StudentId, CategoryId, Title, Description, Priority, Status, AttachmentPath)
OUTPUT INSERTED.ComplaintId
VALUES (@studentId, @categoryId, @title, @description, @priority, N'New', @attachment);";

                using (var command = new SqlCommand(insertComplaint, connection, transaction))
                {
                    command.Parameters.Add(Db.Param("@studentId", SqlDbType.NVarChar, studentId, 20));
                    command.Parameters.Add(Db.Param("@categoryId", SqlDbType.Int, categoryId));
                    command.Parameters.Add(Db.Param("@title", SqlDbType.NVarChar, title, 100));
                    command.Parameters.Add(Db.Param("@description", SqlDbType.NVarChar, description, 2000));
                    command.Parameters.Add(Db.Param("@priority", SqlDbType.NVarChar, priority, 10));
                    command.Parameters.Add(Db.Param("@attachment", SqlDbType.NVarChar, NullIfEmpty(attachmentPath), 260));
                    newId = Convert.ToInt32(command.ExecuteScalar());
                }

                const string insertHistory = @"
INSERT INTO dbo.ComplaintHistory (ComplaintId, OldStatus, NewStatus, Response, StudentNotified, ChangedBy)
VALUES (@complaintId, NULL, N'New', N'Complaint submitted.', 0, @changedBy);";

                using (var command = new SqlCommand(insertHistory, connection, transaction))
                {
                    command.Parameters.Add(Db.Param("@complaintId", SqlDbType.Int, newId));
                    command.Parameters.Add(Db.Param("@changedBy", SqlDbType.NVarChar, studentId, 100));
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
                return newId;
            }
            catch
            {
                Db.SafeRollback(transaction);
                throw;
            }
        }

        // ───────────────────────── UPDATE (transaction) ─────────────────────────

        /// <summary>
        /// Changes status / priority / assigned department and records the change in the history table.
        /// The UPDATE and the history INSERT run in ONE transaction (Commit together or Rollback together).
        /// Returns the number of complaint rows that were updated (1 on success).
        /// </summary>
        public static int Update(int complaintId, string newStatus, string priority, int? departmentId,
                                 string? response, bool notifyStudent, string changedBy)
        {
            using var connection = Db.OpenConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                // Step 1: read the current status (needed for the history row)
                string? oldStatus;
                using (var command = new SqlCommand(
                    "SELECT Status FROM dbo.Complaints WHERE ComplaintId = @id;", connection, transaction))
                {
                    command.Parameters.Add(Db.Param("@id", SqlDbType.Int, complaintId));
                    oldStatus = command.ExecuteScalar() as string;
                }

                if (oldStatus == null)
                    throw new InvalidOperationException("This complaint no longer exists. Reload the list and try again.");

                // Step 2: update the complaint
                int rows;
                const string update = @"
UPDATE dbo.Complaints
   SET Status = @status,
       Priority = @priority,
       AssignedDepartmentId = @departmentId,
       UpdatedAt = SYSDATETIME()
 WHERE ComplaintId = @id;";

                using (var command = new SqlCommand(update, connection, transaction))
                {
                    command.Parameters.Add(Db.Param("@status", SqlDbType.NVarChar, newStatus, 20));
                    command.Parameters.Add(Db.Param("@priority", SqlDbType.NVarChar, priority, 10));
                    command.Parameters.Add(Db.Param("@departmentId", SqlDbType.Int, departmentId));
                    command.Parameters.Add(Db.Param("@id", SqlDbType.Int, complaintId));
                    rows = command.ExecuteNonQuery();
                }

                if (rows != 1)
                    throw new InvalidOperationException("The complaint could not be updated.");

                // Step 3: write the history row
                const string history = @"
INSERT INTO dbo.ComplaintHistory (ComplaintId, OldStatus, NewStatus, Response, StudentNotified, ChangedBy)
VALUES (@id, @oldStatus, @newStatus, @response, @notified, @changedBy);";

                using (var command = new SqlCommand(history, connection, transaction))
                {
                    command.Parameters.Add(Db.Param("@id", SqlDbType.Int, complaintId));
                    command.Parameters.Add(Db.Param("@oldStatus", SqlDbType.NVarChar, oldStatus, 20));
                    command.Parameters.Add(Db.Param("@newStatus", SqlDbType.NVarChar, newStatus, 20));
                    command.Parameters.Add(Db.Param("@response", SqlDbType.NVarChar, NullIfEmpty(response), 500));
                    command.Parameters.Add(Db.Param("@notified", SqlDbType.Bit, notifyStudent));
                    command.Parameters.Add(Db.Param("@changedBy", SqlDbType.NVarChar, changedBy, 100));
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
                return rows;
            }
            catch
            {
                Db.SafeRollback(transaction);
                throw;
            }
        }

        // ───────────────────────── DELETE (transaction) ─────────────────────────

        /// <summary>
        /// Deletes a complaint together with its history rows (child rows first, because of the foreign key).
        /// Both DELETE commands run in ONE transaction. Returns the number of complaints deleted (0 or 1).
        /// </summary>
        public static int Delete(int complaintId)
        {
            using var connection = Db.OpenConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                using (var command = new SqlCommand(
                    "DELETE FROM dbo.ComplaintHistory WHERE ComplaintId = @id;", connection, transaction))
                {
                    command.Parameters.Add(Db.Param("@id", SqlDbType.Int, complaintId));
                    command.ExecuteNonQuery();
                }

                int rows;
                using (var command = new SqlCommand(
                    "DELETE FROM dbo.Complaints WHERE ComplaintId = @id;", connection, transaction))
                {
                    command.Parameters.Add(Db.Param("@id", SqlDbType.Int, complaintId));
                    rows = command.ExecuteNonQuery();
                }

                transaction.Commit();
                return rows;
            }
            catch
            {
                Db.SafeRollback(transaction);
                throw;
            }
        }

        // ───────────────────────── Reports / statistics ─────────────────────────

        /// <summary>Number of complaints per status (all students, or one student when studentId is given).</summary>
        public static List<KeyValuePair<string, int>> CountByStatus(string? studentId = null) =>
            Db.GetCounts(
                @"SELECT Status, COUNT(*) FROM dbo.Complaints
                  WHERE (@studentId IS NULL OR StudentId = @studentId)
                  GROUP BY Status ORDER BY COUNT(*) DESC, Status;",
                Db.Param("@studentId", SqlDbType.NVarChar, studentId, 20));

        /// <summary>Number of complaints per category, largest first.</summary>
        public static List<KeyValuePair<string, int>> CountByCategory() =>
            Db.GetCounts(
                @"SELECT cat.Name, COUNT(*) FROM dbo.Complaints c
                  JOIN dbo.Categories cat ON cat.CategoryId = c.CategoryId
                  GROUP BY cat.Name ORDER BY COUNT(*) DESC, cat.Name;");

        /// <summary>Total number of complaints (ExecuteScalar).</summary>
        public static int CountAll() =>
            Convert.ToInt32(Db.GetScalar("SELECT COUNT(*) FROM dbo.Complaints;"));

        /// <summary>The category with the most complaints, or null when there are no complaints.</summary>
        public static string? MostFrequentCategory() =>
            Db.GetScalar(
                @"SELECT TOP (1) cat.Name FROM dbo.Complaints c
                  JOIN dbo.Categories cat ON cat.CategoryId = c.CategoryId
                  GROUP BY cat.Name ORDER BY COUNT(*) DESC, cat.Name;") as string;

        /// <summary>
        /// Average number of days from submission to the last update of complaints that are Resolved or Closed.
        /// Returns null (SQL NULL) when no complaint has been resolved yet.
        /// </summary>
        public static double? AverageResolutionDays()
        {
            object? value = Db.GetScalar(
                @"SELECT AVG(CAST(DATEDIFF(HOUR, SubmittedAt, UpdatedAt) AS FLOAT)) / 24.0
                  FROM dbo.Complaints
                  WHERE Status IN (N'Resolved', N'Closed') AND UpdatedAt IS NOT NULL;");

            return value == null ? null : Convert.ToDouble(value);
        }

        // ───────────────────────── helpers ─────────────────────────

        private static string? NullIfEmpty(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>"%text%" for LIKE, with the LIKE wildcards in the user's text escaped. Null when empty.</summary>
        private static string? LikePattern(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            string escaped = text.Trim()
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("_", "[_]");
            return "%" + escaped + "%";
        }
    }
}
