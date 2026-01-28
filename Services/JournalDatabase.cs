using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SQLite;
using JournalApp.Models;

namespace JournalApp.Services
{
    public class JournalDatabase
    {
        private readonly SQLiteAsyncConnection _database;

        public JournalDatabase()
        {
            var dbPath = Path.Combine(
                FileSystem.AppDataDirectory,
                "journalWritting.db");

            _database = new SQLiteAsyncConnection(dbPath);

            // Create tables
            _database.CreateTableAsync<JournalEntry>().Wait();
            _database.CreateTableAsync<Tag>().Wait();
            _database.CreateTableAsync<EntryTag>().Wait();
        }

        
        public Task<List<JournalEntry>> GetEntriesAsync()
        {
            return _database.Table<JournalEntry>()
                            .OrderByDescending(e => e.EntryDate)
                            .ToListAsync();
        }

        // Get journal entries within a date range
        public Task<List<JournalEntry>> GetEntriesByDateRangeAsync(DateTime start, DateTime end)
        {
            var startDate = start.Date;
            var endDate = end.Date.AddDays(1).AddTicks(-1); // Include until the end of the selected day

            return _database.Table<JournalEntry>()
                            .Where(e => e.EntryDate >= startDate && e.EntryDate <= endDate)
                            .OrderByDescending(e => e.EntryDate)
                            .ToListAsync();
        }

        // Get journal entry by specific date (use date range to ignore time component)
        public Task<JournalEntry> GetEntryByDateAsync(DateTime date)
        {
            var start = date.Date;
            var end = start.AddDays(1);

            return _database.Table<JournalEntry>()
                            .Where(e => e.EntryDate >= start && e.EntryDate < end)
                            .FirstOrDefaultAsync();
        }

        // Get today's entry (use date-range to ignore time component)
        public Task<JournalEntry> GetTodayEntryAsync()
        {
            var start = DateTime.Today;
            var end = start.AddDays(1);
            return _database.Table<JournalEntry>()
                            .Where(e => e.EntryDate >= start && e.EntryDate < end)
                            .FirstOrDefaultAsync();
        }

        // Insert or update entry
        public Task<int> SaveEntryAsync(JournalEntry entry)
        {
            // Normalize EntryDate to date-only to ensure queries by date work reliably
            entry.EntryDate = entry.EntryDate.Date;

            if (entry.Id != 0)
                return _database.UpdateAsync(entry);
            else
                return _database.InsertAsync(entry);
        }

        // Delete entry
        public async Task<int> DeleteEntryAsync(JournalEntry entry)
        {
            if (entry.Id != 0)
            {
                // Clean up associated tags first
                await _database.Table<EntryTag>()
                                .Where(et => et.EntryId == entry.Id)
                                .DeleteAsync();
            }
            return await _database.DeleteAsync(entry);
        }

        // -------------------- TAG METHODS --------------------

        // Add new tag or get existing by name
        public async Task<Tag> GetOrAddTagAsync(string name)
        {
            var tag = await _database.Table<Tag>()
                                     .Where(t => t.Name == name)
                                     .FirstOrDefaultAsync();

            if (tag == null)
            {
                tag = new Tag { Name = name };
                await _database.InsertAsync(tag);
            }
            return tag;
        }

        // Assign a tag to a journal entry
        public async Task AssignTagToEntry(int entryId, int tagId)
        {
            var existing = await _database.Table<EntryTag>()
                                          .Where(et => et.EntryId == entryId && et.TagId == tagId)
                                          .FirstOrDefaultAsync();

            if (existing == null)
                await _database.InsertAsync(new EntryTag { EntryId = entryId, TagId = tagId });
        }

        // Get all tags for a specific entry (single efficient DB call using JOIN)
        public async Task<List<Tag>> GetTagsForEntry(int entryId)
        {
            if (entryId == 0)
                return new List<Tag>();

            // Use a single SQL JOIN to fetch all tags for the entry in one DB call
            var tags = await _database.QueryAsync<Tag>(
                "SELECT Tag.* FROM Tag INNER JOIN EntryTag ON Tag.Id = EntryTag.TagId WHERE EntryTag.EntryId = ? ORDER BY Tag.Name",
                entryId);

            return tags ?? new List<Tag>();
        }

        // Helper to populate the ignored navigation property on a JournalEntry
        public async Task PopulateTagsAsync(JournalEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            if (entry.Id == 0)
            {
                entry.Tags = new List<Tag>();
                return;
            }

            entry.Tags = await GetTagsForEntry(entry.Id);
        }

        // Optional: Get all tags in DB
        public Task<List<Tag>> GetAllTagsAsync()
        {
            return _database.Table<Tag>().ToListAsync();
        }

        // Optional: Remove a tag from an entry
        public Task<int> RemoveTagFromEntry(int entryId, int tagId)
        {
            return _database.Table<EntryTag>()
                            .Where(et => et.EntryId == entryId && et.TagId == tagId)
                            .DeleteAsync();
        }

        // -------------------- STATS METHODS --------------------

        public async Task<JournalAnalytics> GetAnalyticsAsync()
        {
            var analytics = new JournalAnalytics();
            var allEntries = await GetEntriesAsync();

            if (allEntries.Count == 0)
                return analytics;

            analytics.TotalEntries = allEntries.Count;

            // 1. Process Entries for Words & Moods
            foreach (var entry in allEntries)
            {
                // Word Count
                if (!string.IsNullOrWhiteSpace(entry.Content))
                {
                    int words = entry.Content.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
                    analytics.TotalWords += words;

                    // Daily Trend (Last 30 Days)
                    if ((DateTime.Today - entry.EntryDate.Date).TotalDays <= 30)
                    {
                        var daily = analytics.WordCountTrend.FirstOrDefault(d => d.Date == entry.EntryDate.Date);
                        if (daily == null)
                        {
                            daily = new DailyWordCount { Date = entry.EntryDate.Date, Count = 0 };
                            analytics.WordCountTrend.Add(daily);
                        }
                        daily.Count += words;
                    }
                }

                // Mood Distribution
                if (!string.IsNullOrEmpty(entry.Moods))
                {
                    // Format is "PrimaryMood,SecondaryMood;..." or just "PrimaryMood"
                    // We'll just take all distinct moods listed
                    var moodTokens = entry.Moods.Split(';', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var token in moodTokens)
                    {
                        var specificMoods = token.Split(',', StringSplitOptions.RemoveEmptyEntries);
                        foreach (var m in specificMoods)
                        {
                            var standardizedMood = char.ToUpper(m[0]) + m.Substring(1).ToLower(); // Capitalize
                            if (analytics.MoodDistribution.ContainsKey(standardizedMood))
                                analytics.MoodDistribution[standardizedMood]++;
                            else
                                analytics.MoodDistribution[standardizedMood] = 1;
                        }
                    }
                }
            }

            // Fill in missing dates for the last 14 days in trend for smoother chart
            for (int i = 0; i < 14; i++)
            {
                var d = DateTime.Today.AddDays(-i);
                if (!analytics.WordCountTrend.Any(x => x.Date == d))
                {
                    analytics.WordCountTrend.Add(new DailyWordCount { Date = d, Count = 0 });
                }
            }
            analytics.WordCountTrend = analytics.WordCountTrend.OrderBy(x => x.Date).ToList();


            // Top Mood
            if (analytics.MoodDistribution.Any())
            {
                analytics.MostFrequentMood = analytics.MoodDistribution.OrderByDescending(x => x.Value).First().Key;
            }

            // 2. Tag Usage (In-Memory Aggregation)
            var allTags = await _database.Table<Tag>().ToListAsync();
            var allEntryTags = await _database.Table<EntryTag>().ToListAsync();

            var tagCounts = allEntryTags
                .GroupBy(et => et.TagId)
                .Select(g => new { TagId = g.Key, Count = g.Count() })
                .ToList();

            foreach (var tc in tagCounts)
            {
                var tag = allTags.FirstOrDefault(t => t.Id == tc.TagId);
                if (tag != null)
                {
                    analytics.TagUsage[tag.Name] = tc.Count;
                }
            }
            // Sort Tags
            analytics.TagUsage = analytics.TagUsage.OrderByDescending(x => x.Value).ToDictionary(x => x.Key, x => x.Value);

            return analytics;
        }

        public async Task<JournalStats> GetJournalStatsAsync()
        {
            var allEntries = await GetEntriesAsync();
            var stats = new JournalStats
            {
                TotalEntries = allEntries.Count
            };

            if (allEntries.Count == 0)
                return stats;

            // --- Streak Calculation ---
            var dates = allEntries.Select(e => e.EntryDate.Date).Distinct().OrderByDescending(d => d).ToList();
            
            // 1. Current Streak
            // Check if streak is active (entry today OR yesterday)
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            int currentStreak = 0;

            if (dates.Contains(today))
            {
                currentStreak = 1;
                var checkDate = today.AddDays(-1);
                while (dates.Contains(checkDate))
                {
                    currentStreak++;
                    checkDate = checkDate.AddDays(-1);
                }
            }
            else if (dates.Contains(yesterday))
            {
                currentStreak = 1;
                var checkDate = yesterday.AddDays(-1);
                while (dates.Contains(checkDate))
                {
                    currentStreak++;
                    checkDate = checkDate.AddDays(-1);
                }
            }
            stats.CurrentStreak = currentStreak;

            // 2. Longest Streak
            int maxStreak = 0;
            int tempStreak = 0;
            
            // Sort ascending for easier iteration
            var ascDates = dates.OrderBy(d => d).ToList();
            
            for (int i = 0; i < ascDates.Count; i++)
            {
                if (i == 0) 
                {
                    tempStreak = 1;
                }
                else
                {
                    if (ascDates[i] == ascDates[i - 1].AddDays(1))
                    {
                        tempStreak++;
                    }
                    else
                    {
                        maxStreak = Math.Max(maxStreak, tempStreak);
                        tempStreak = 1;
                    }
                }
            }
            maxStreak = Math.Max(maxStreak, tempStreak);
            stats.LongestStreak = maxStreak;

            // 3. Top Mood
            var allMoods = allEntries
                .Where(e => !string.IsNullOrEmpty(e.Moods))
                .SelectMany(e => e.Moods.Split(';')[0].Split(',')) // Take primary mood
                .ToList();

            if (allMoods.Any())
            {
                stats.TopMood = allMoods
                    .GroupBy(m => m)
                    .OrderByDescending(g => g.Count())
                    .First()
                    .Key;
            }

            return stats;
        }
    }
}
