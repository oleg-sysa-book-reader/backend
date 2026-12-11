using BookReader.Core.Models.DTO.Books;

namespace BookReader.Core.Abstract.Services
{
    public interface IStorageService
    {
        Task<UploadFileResultDTO> SaveBookToStorageAsync(string storagePath, Stream stream,
            string fileName, int userId, CancellationToken token = default);
        Task<UploadFileResultDTO> SaveParsedBookToStorageAsync(int userId,
            int bookId,
            CompositeNodeDTO data,
            CancellationToken token = default);

        Task<bool> DeleteBookFromStorage(int userId, string fileName);
        Task<bool> DeleteParsedBookFromStorage(int userId, int bookId, CancellationToken token);
        Task<Stream> GetBookAsync(string path, CancellationToken cancellationToken = default);
        Task<Stream> GetParsedBookAsync(string path, CancellationToken cancellationToken = default);
    }
}
