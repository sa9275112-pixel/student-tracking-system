using System.Data;
using Microsoft.Data.SqlClient;
using StudentComplaintTracking.Data;

namespace StudentComplaintTracking.Reports
{
    public class ImportProgress
    {
        public int Percent { get; set; }
        public int Imported { get; set; }
        public int Failed { get; set; }
        public string? Message { get; set; }
    }

    public class ImportResult
    {
        public int Total { get; set; }
        public int Imported { get; set; }
        public int Failed { get; set; }
    }

    public static class CsvImporter
    {
        public const string Header = "StudentId,Category,Priority,Title,Description";
        public const int WorkerCount = 3;
        private static readonly string[] Priorities = { "Low", "Medium", "High", "Urgent" };

        public static async Task ImportAsync(string path, ImportResult result, IProgress<ImportProgress> progress, CancellationToken token)
        {
            string[] lines = await File.ReadAllLinesAsync(path, token);
            if (lines.Length < 2)
                throw new InvalidDataException("The file has no data rows.");
            if (!lines[0].Trim().Equals(Header, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The first line must be: " + Header);

            Dictionary<string, int> categories = await Task.Run(LoadCategories, token);

            result.Total = lines.Length - 1;
            var locker = new object();
            int nextLine = 1;

            var workers = new List<Task>();
            for (int w = 0; w < WorkerCount; w++)
            {
                workers.Add(Task.Run(() =>
                {
                    while (true)
                    {
                        token.ThrowIfCancellationRequested();

                        int lineIndex;
                        lock (locker)
                        {
                            if (nextLine >= lines.Length)
                                return;
                            lineIndex = nextLine;
                            nextLine++;
                        }

                        string? error = ImportLine(lines[lineIndex], categories);

                        var report = new ImportProgress();
                        lock (locker)
                        {
                            if (error == null)
                                result.Imported++;
                            else
                                result.Failed++;

                            report.Imported = result.Imported;
                            report.Failed = result.Failed;
                            report.Percent = (result.Imported + result.Failed) * 100 / result.Total;
                        }

                        if (error != null)
                            report.Message = "Line " + (lineIndex + 1) + ": " + error;
                        progress.Report(report);
                    }
                }, token));
            }

            await Task.WhenAll(workers);
        }

        private static Dictionary<string, int> LoadCategories()
        {
            var categories = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in ComplaintRepository.GetCategories().Rows)
                categories[(string)row["Name"]] = (int)row["CategoryId"];
            return categories;
        }

        private static string? ImportLine(string line, Dictionary<string, int> categories)
        {
            if (string.IsNullOrWhiteSpace(line))
                return "empty line";

            string[] parts = line.Split(',', 5);
            if (parts.Length != 5)
                return "expected 5 values separated by commas";

            string studentId = parts[0].Trim();
            string category = parts[1].Trim();
            string priority = parts[2].Trim();
            string title = parts[3].Trim();
            string description = parts[4].Trim();

            if (studentId == "")
                return "student ID is empty";
            if (!categories.TryGetValue(category, out int categoryId))
                return "unknown category '" + category + "'";
            if (!Priorities.Contains(priority))
                return "priority must be Low, Medium, High or Urgent";
            if (title.Length < 5 || title.Length > 100)
                return "title must be 5 - 100 characters";
            if (description.Length < 10 || description.Length > 2000)
                return "description must be 10 - 2000 characters";

            try
            {
                ComplaintRepository.Insert(studentId, categoryId, title, description, priority, null);
                return null;
            }
            catch (SqlException ex)
            {
                return DbErrors.Describe(ex);
            }
        }

        public static void WriteSampleFile(string path, int rows, bool includeInvalid, Action<int> reportPercent, CancellationToken token)
        {
            string[] categories = { "Academic", "Administrative", "Facilities", "Financial", "IT Services", "Student Affairs" };
            string[] priorities = { "Low", "Medium", "High", "Urgent" };
            string[] topics =
            {
                "Projector not working in lecture hall", "Late grade publication", "Wi-Fi drops in the library",
                "Air conditioning broken in lab", "Fee payment not recorded", "Course registration error",
                "Noise near the study area", "Email account locked", "Bus schedule changes", "Cafeteria hygiene"
            };
            var random = new Random(2026);

            using var writer = new StreamWriter(path);
            writer.WriteLine(Header);
            for (int i = 1; i <= rows; i++)
            {
                token.ThrowIfCancellationRequested();

                string studentId = "S" + (1001 + random.Next(10));
                string category = categories[random.Next(categories.Length)];
                string topic = topics[random.Next(topics.Length)];

                if (includeInvalid && i % 25 == 0)
                    studentId = "S9999";
                if (includeInvalid && i % 40 == 0)
                    category = "Unknown";

                writer.WriteLine(studentId + "," + category + "," + priorities[random.Next(priorities.Length)] + "," +
                                 topic + " #" + i + "," +
                                 "Imported test complaint " + i + ": " + topic.ToLowerInvariant() + ". Please check and fix it soon.");

                if (i % Math.Max(1, rows / 100) == 0)
                    reportPercent(i * 100 / rows);
            }
            reportPercent(100);
        }
    }
}
