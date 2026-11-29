using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace StudentComplaintTracking.Data
{
    /// <summary>Login checks against the Students and Admins tables (passwords are stored as SHA-256 hashes).</summary>
    public static class AuthService
    {
        /// <summary>Returns the student when the ID and password match; otherwise null.</summary>
        public static UserInfo? ValidateStudent(string studentId, string password)
        {
            const string sql =
                "SELECT StudentId, FullName FROM dbo.Students WHERE StudentId = @id AND PasswordHash = @hash;";

            using var connection = Db.OpenConnection();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(Db.Param("@id", SqlDbType.NVarChar, studentId, 20));
            command.Parameters.Add(Db.Param("@hash", SqlDbType.Char, HashPassword(password), 64));

            using var reader = command.ExecuteReader();
            return reader.Read() ? new UserInfo(reader.GetString(0), reader.GetString(1)) : null;
        }

        /// <summary>Returns the admin when the username and password match; otherwise null.</summary>
        public static UserInfo? ValidateAdmin(string username, string password)
        {
            const string sql =
                "SELECT Username, FullName FROM dbo.Admins WHERE Username = @user AND PasswordHash = @hash;";

            using var connection = Db.OpenConnection();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(Db.Param("@user", SqlDbType.NVarChar, username, 50));
            command.Parameters.Add(Db.Param("@hash", SqlDbType.Char, HashPassword(password), 64));

            using var reader = command.ExecuteReader();
            return reader.Read() ? new UserInfo(reader.GetString(0), reader.GetString(1)) : null;
        }

        /// <summary>SHA-256 of the UTF-8 password as lower-case hex (64 characters).</summary>
        public static string HashPassword(string password)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
