using BookReader.Core.Enums;

namespace BookReader.Core.Models.DTO.Books
{
    public class BookDTO
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public required string OriginalFileName { get; set; }
        public required string Title { get; set; }
        public required string Author { get; set; }
        public required string StoragePath { get; set; }
        public string? ParsedFilesPath { get; set; }
        public long FileSize { get; set; }
        public int ChaptersCount { get; set; }
        public int Status { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public bool Deleted { get; set; }
        public int Bookmark { get; set; }
    }
}
