using System.Collections.Generic;

namespace JournalApp.Models
{
    public class JournalAnalytics
    {
        public int TotalEntries { get; set; }
        public int TotalWords { get; set; }
        
        // Mood Analysis
        public string MostFrequentMood { get; set; }
        public Dictionary<string, int> MoodDistribution { get; set; } = new();

        // Tag Analysis
        public Dictionary<string, int> TagUsage { get; set; } = new();

        // Trend Analysis
        public List<DailyWordCount> WordCountTrend { get; set; } = new();
    }

    public class DailyWordCount
    {
        public DateTime Date { get; set; }
        public int Count { get; set; }
    }
}
