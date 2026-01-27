using SQLite;

namespace JournalApp.Models
{
    public class JournalEntry
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Unique]
        public DateTime EntryDate { get; set; }   // One entry per day

        public string Title { get; set; }

        public string Content { get; set; }       // Markdown text

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public string Moods { get; set; } // Stores primary;secondary1,secondary2
        public List<Tag> Tags { get; internal set; }
    }
}
