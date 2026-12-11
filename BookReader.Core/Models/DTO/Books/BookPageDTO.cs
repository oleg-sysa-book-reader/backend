using BookReader.Core.Abstract.Business;

namespace BookReader.Core.Models.DTO.Books
{
    public class BookPageDTO
    {
        public int Number { get; set; }
        public required List<ITextElement> Paragraphs { get; set; }
    }
}
