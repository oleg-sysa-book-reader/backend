using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Books;
namespace BookReader.Core.Abstract.Services
{
    public interface IDocumentNodeService
    {
        Task<ServiceResult<BookViewResultDTO>> GetPageContentAsync(int userId, int bookId,
            int pageNumber,
            bool useBookmark,
            CancellationToken token);
    }
}
