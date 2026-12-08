using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;
using StudentComplaintTracking.Reports;

namespace StudentComplaintTracking.Data
{
    public static class ComplaintQueries
    {
        public static async Task<string?> GetStudentNameAsync(string studentId)
        {
            using var connection = new SqlConnection(DbConfig.ConnectionString);
            await connection.OpenAsync();
            using var command = new SqlCommand("SELECT FullName FROM dbo.Students WHERE StudentId = @id;", connection);
            command.Parameters.Add(Db.Param("@id", SqlDbType.NVarChar, studentId, 20));
            object? result = await command.ExecuteScalarAsync();
            return result as string;
        }

        public static async Task<string?> GetStatusTextAsync(string studentId, string code)
        {
            const string sql = @"
SELECT c.Code, c.Title, c.Status, c.Priority, ISNULL(d.Name, N'Unassigned'),
       (SELECT TOP (1) h.Response FROM dbo.ComplaintHistory h
         WHERE h.ComplaintId = c.ComplaintId AND h.StudentNotified = 1 AND h.Response IS NOT NULL
         ORDER BY h.ChangedAt DESC, h.HistoryId DESC)
FROM dbo.Complaints c
LEFT JOIN dbo.Departments d ON d.DepartmentId = c.AssignedDepartmentId
WHERE c.StudentId = @studentId AND c.Code = @code;";

            using var connection = new SqlConnection(DbConfig.ConnectionString);
            await connection.OpenAsync();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(Db.Param("@studentId", SqlDbType.NVarChar, studentId, 20));
            command.Parameters.Add(Db.Param("@code", SqlDbType.NVarChar, code, 20));

            using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            string text = reader.GetString(0) + " \"" + reader.GetString(1) + "\" is " + reader.GetString(2) +
                          " (priority " + reader.GetString(3) + ", assigned to " + reader.GetString(4) + ").";
            if (!reader.IsDBNull(5))
                text += " Response: " + reader.GetString(5);
            return text;
        }

        public static async Task<string> GetListTextAsync(string studentId)
        {
            const string sql = @"
SELECT c.Code, c.Title, c.Status, c.Priority, c.SubmittedAt
FROM dbo.Complaints c
WHERE c.StudentId = @studentId
ORDER BY c.SubmittedAt DESC, c.ComplaintId DESC;";

            using var connection = new SqlConnection(DbConfig.ConnectionString);
            await connection.OpenAsync();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(Db.Param("@studentId", SqlDbType.NVarChar, studentId, 20));

            var text = new StringBuilder();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (text.Length > 0)
                    text.Append('\n');
                text.Append(Clean(reader.GetString(0))).Append('\t')
                    .Append(Clean(reader.GetString(1))).Append('\t')
                    .Append(Clean(reader.GetString(2))).Append('\t')
                    .Append(Clean(reader.GetString(3))).Append('\t')
                    .Append(reader.GetDateTime(4).ToString("dd/MM/yyyy"));
            }
            return text.ToString();
        }

        public static async Task<(string StudentId, string Code, string Title)?> GetComplaintOwnerAsync(int complaintId)
        {
            using var connection = new SqlConnection(DbConfig.ConnectionString);
            await connection.OpenAsync();
            using var command = new SqlCommand(
                "SELECT StudentId, Code, Title FROM dbo.Complaints WHERE ComplaintId = @id;", connection);
            command.Parameters.Add(Db.Param("@id", SqlDbType.Int, complaintId));

            using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;
            return (reader.GetString(0), reader.GetString(1), reader.GetString(2));
        }

        public static async Task<List<ReportRow>> GetReportRowsAsync(CancellationToken token)
        {
            const string sql = @"
SELECT c.Code, c.Title, c.Description, cat.Name, c.Status, c.Priority, c.SubmittedAt, c.UpdatedAt
FROM dbo.Complaints c
JOIN dbo.Categories cat ON cat.CategoryId = c.CategoryId
ORDER BY c.ComplaintId;";

            var rows = new List<ReportRow>();
            using var connection = new SqlConnection(DbConfig.ConnectionString);
            await connection.OpenAsync(token);
            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync(token);
            while (await reader.ReadAsync(token))
            {
                rows.Add(new ReportRow
                {
                    Code = reader.GetString(0),
                    Title = reader.GetString(1),
                    Description = reader.GetString(2),
                    Category = reader.GetString(3),
                    Status = reader.GetString(4),
                    Priority = reader.GetString(5),
                    SubmittedAt = reader.GetDateTime(6),
                    UpdatedAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7)
                });
            }
            return rows;
        }

        private static string Clean(string value) => value.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
    }
}
