namespace BookReader.Core.Models.DTO.Books
{
    public class BookStateDTO
    {
        public int BookId { get; set; }
        public int NumberOfPages { get; set; }
        public bool IsLastPage { get; set; }
        public int Index { get; set; }
        public Dictionary<int, BookPageDTO> Pages { get; set; } = new Dictionary<int, BookPageDTO>();
    }
}
