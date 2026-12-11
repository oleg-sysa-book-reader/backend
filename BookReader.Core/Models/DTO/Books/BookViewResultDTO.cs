namespace BookReader.Core.Models.DTO.Books
{
    public record BookViewResultDTO
    {
        public int Index { get; set; }
        public bool IsLastChapter { get; set; }
        public int NumberOfPages { get; set; }
        public bool IsLastPage { get; set; }
        public required string Content { get; set; }
        public int CurrentPageNumber { get; set; }

    }
}
