namespace StudentComplaintTracking.Data
{
    /// <summary>Who is logged in right now (set after a successful login).</summary>
    public static class Session
    {
        public static string? StudentId { get; private set; }
        public static string? StudentName { get; private set; }
        public static string? AdminName { get; private set; }

        public static void SignInStudent(UserInfo student)
        {
            StudentId = student.Id;
            StudentName = student.FullName;
        }

        public static void SignInAdmin(UserInfo admin)
        {
            AdminName = admin.FullName;
        }

        public static void SignOutStudent()
        {
            StudentId = null;
            StudentName = null;
        }

        public static void SignOutAdmin()
        {
            AdminName = null;
        }
    }

    /// <summary>Id and display name of a user that passed the login check.</summary>
    public sealed record UserInfo(string Id, string FullName);
}
