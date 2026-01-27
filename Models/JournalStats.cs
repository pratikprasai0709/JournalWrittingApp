using System;

namespace JournalApp.Models
{
    public class JournalStats
    {
        public int TotalEntries { get; set; }
        public int CurrentStreak { get; set; }
        public int LongestStreak { get; set; }
        public string TopMood { get; set; } = "Neutral";
    }
}
