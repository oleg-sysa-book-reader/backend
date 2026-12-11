namespace BookReader.BookProcessor.Abstract
{
    public interface IBookParserService
    {
        Task<bool> ParseBook(int userId, int bookId, string? correlationId, CancellationToken token);
    }
}


