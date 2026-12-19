using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Services
{
    public interface IBookService
    {
        Task<ServiceResult<IEnumerable<BookDTO>>> GetByUserIdAsync(int userId, CancellationToken token);
        Task<ServiceResult<Book?>> GetBookByUserAndFileNameAsync(int userId, string fileName, CancellationToken token);
        Task<ServiceResult<UploadBookResultDTO>> UploadAsync(Stream stream,
            UploadBookDetailsDTO details,
            CancellationToken token);
        Task<ServiceResult<bool>> DeleteAsync(int userId, int bookId,
            CancellationToken token);
    }
}
