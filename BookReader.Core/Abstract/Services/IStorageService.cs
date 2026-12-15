using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.DTO.Learning;

namespace BookReader.Core.Abstract.Services
{
    public interface IStorageService
    {
        Task<UploadBookFileResultDTO> SaveBookToStorageAsync(string storagePath, Stream stream,
            string fileName, CancellationToken token = default);
        Task<UploadImportWordsFileResultDTO> SaveImportWordsFileToStorageAsync(string storagePath, Stream stream,
            string fileName, CancellationToken token = default);
        Task<UploadBookFileResultDTO> SaveParsedBookToStorageAsync(int userId, int bookId,
            CompositeNodeDTO data,
            CancellationToken token = default);

        Task<bool> DeleteBookFromStorage(string fileName);
        Task<bool> DeleteParsedBookFromStorage(int bookId, CancellationToken token);
        Task<bool> DeleteLearningWordsFilesFromStorage(int userId, CancellationToken token);
        Task<Stream> GetBookAsync(string path, CancellationToken cancellationToken = default);
        
        Task<Stream> GetParsedBookAsync(string path, CancellationToken cancellationToken = default);

        Task<Stream> GetImportWordsFileAsync(string path, CancellationToken cancellationToken = default);
    }
}
