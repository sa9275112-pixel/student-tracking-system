using System.Text;

namespace StudentComplaintTracking.Reports
{
    public class ReportRow
    {
        public string Code { get; set; } = "";
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Category { get; set; } = "";
        public string Status { get; set; } = "";
        public string Priority { get; set; } = "";
        public DateTime SubmittedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CategoryStats
    {
        public string Category { get; set; } = "";
        public int Total { get; set; }
        public int Open { get; set; }
        public int Resolved { get; set; }
        public int Overdue { get; set; }
    }

    public class ReportResult
    {
        public Dictionary<string, CategoryStats> Categories { get; } = new Dictionary<string, CategoryStats>();
        public Dictionary<string, int> Keywords { get; } = new Dictionary<string, int>();
        public List<string> OverdueCodes { get; } = new List<string>();
        public int Total { get; set; }
        public int Open { get; set; }
        public int Resolved { get; set; }
        public double TotalResolutionDays { get; set; }
        public int WorkerCount { get; set; }
        public TimeSpan Duration { get; set; }

        public string ToText()
        {
            var text = new StringBuilder();
            text.AppendLine("STUDENT COMPLAINTS ANALYSIS REPORT");
            text.AppendLine("Generated: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));
            text.AppendLine("Worker tasks: " + WorkerCount + "   Time: " + Duration.TotalMilliseconds.ToString("0") + " ms");
            text.AppendLine();
            text.AppendLine("Total complaints: " + Total);
            text.AppendLine("Open: " + Open + "   Resolved/Closed: " + Resolved);
            text.AppendLine("Average resolution time: " + (Resolved > 0 ? (TotalResolutionDays / Resolved).ToString("0.0") + " days" : "n/a"));
            text.AppendLine("Overdue (open more than " + ReportBuilder.OverdueDays + " days): " + OverdueCodes.Count +
                            (OverdueCodes.Count > 0 ? " - " + string.Join(", ", OverdueCodes.OrderBy(c => c).Take(15)) : ""));
            text.AppendLine();
            text.AppendLine("By category:");
            foreach (CategoryStats stats in Categories.Values.OrderByDescending(c => c.Total))
                text.AppendLine("  " + stats.Category + ": " + stats.Total + " total, " + stats.Open + " open, " +
                                stats.Resolved + " resolved, " + stats.Overdue + " overdue");
            text.AppendLine();
            text.AppendLine("Most common words in complaints:");
            foreach (var word in Keywords.OrderByDescending(k => k.Value).ThenBy(k => k.Key).Take(10))
                text.AppendLine("  " + word.Key + " (" + word.Value + ")");
            return text.ToString();
        }
    }

    public static class ReportBuilder
    {
        public const int OverdueDays = 7;

        private static readonly HashSet<string> IgnoredWords = new HashSet<string>
        {
            "the", "and", "for", "with", "that", "this", "from", "are", "was", "were", "has", "have", "not",
            "but", "you", "our", "can", "all", "any", "been", "there", "when", "which", "into", "they", "their",
            "very", "also", "after", "before", "since", "about", "please", "still", "will", "would", "could"
        };

        public static async Task<ReportResult> BuildAsync(List<ReportRow> rows, IProgress<int> progress, CancellationToken token)
        {
            var result = new ReportResult();
            var locker = new object();
            int processed = 0;
            int workers = Math.Max(1, Math.Min(4, Environment.ProcessorCount));
            result.WorkerCount = workers;
            var watch = System.Diagnostics.Stopwatch.StartNew();

            var tasks = new List<Task>();
            for (int w = 0; w < workers; w++)
            {
                int start = w;
                tasks.Add(Task.Run(() =>
                {
                    for (int i = start; i < rows.Count; i += workers)
                    {
                        token.ThrowIfCancellationRequested();

                        ReportRow row = rows[i];
                        bool isResolved = row.Status == "Resolved" || row.Status == "Closed";
                        bool isOpen = row.Status == "New" || row.Status == "Under Review" || row.Status == "In Progress";
                        bool isOverdue = isOpen && (DateTime.Now - row.SubmittedAt).TotalDays > OverdueDays;
                        double resolutionDays = isResolved && row.UpdatedAt.HasValue ? (row.UpdatedAt.Value - row.SubmittedAt).TotalDays : 0;
                        List<string> words = GetWords(row.Title + " " + row.Description);

                        lock (locker)
                        {
                            if (!result.Categories.TryGetValue(row.Category, out CategoryStats? stats))
                            {
                                stats = new CategoryStats { Category = row.Category };
                                result.Categories.Add(row.Category, stats);
                            }

                            stats.Total++;
                            result.Total++;
                            if (isOpen)
                            {
                                stats.Open++;
                                result.Open++;
                            }
                            if (isResolved)
                            {
                                stats.Resolved++;
                                result.Resolved++;
                                result.TotalResolutionDays += resolutionDays;
                            }
                            if (isOverdue)
                            {
                                stats.Overdue++;
                                result.OverdueCodes.Add(row.Code);
                            }
                            foreach (string word in words)
                                result.Keywords[word] = result.Keywords.TryGetValue(word, out int n) ? n + 1 : 1;
                        }

                        int done = Interlocked.Increment(ref processed);
                        progress.Report(done * 100 / rows.Count);
                    }
                }, token));
            }

            await Task.WhenAll(tasks);
            watch.Stop();
            result.Duration = watch.Elapsed;
            return result;
        }

        private static List<string> GetWords(string text)
        {
            var words = new List<string>();
            var current = new StringBuilder();
            foreach (char c in text.ToLowerInvariant() + " ")
            {
                if (char.IsLetter(c))
                {
                    current.Append(c);
                }
                else
                {
                    if (current.Length >= 4 && !IgnoredWords.Contains(current.ToString()))
                        words.Add(current.ToString());
                    current.Clear();
                }
            }
            return words;
        }
    }
}
