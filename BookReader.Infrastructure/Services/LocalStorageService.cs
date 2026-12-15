using BookReader.Core.Abstract.Services;
using BookReader.Core.Business;
using BookReader.Core.Enums;
using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.DTO.Learning;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookReader.Infrastructure.Services
{
    [Obsolete]
    public class LocalStorageService : BaseService<LocalStorageService>, IStorageService
    {
        public LocalStorageService(IConfiguration _config,
            ILogger<LocalStorageService> logger,
            IHttpContextAccessor httpContextAccessor) : base(_config, logger, httpContextAccessor)
        {
        }
        public async Task<UploadBookFileResultDTO> SaveBookToStorageAsync(string storagePath, Stream stream,
            string fileName,CancellationToken token)
        {
            var storageUserPath = Path.Combine(storagePath, UserId.ToString());
            if (string.IsNullOrEmpty(storageUserPath))
                return new UploadBookFileResultDTO(BookStatus.Failed, storageUserPath);
            if (!Directory.Exists(storageUserPath))
            {
                Directory.CreateDirectory(storageUserPath);
            }
            var filePath = Path.Combine(storageUserPath, fileName);
            await using var fileStream = File.Create(filePath);
            await stream.CopyToAsync(fileStream, token);
            return new UploadBookFileResultDTO(BookStatus.SavedToStorage, filePath);
        }

        public async Task<bool> DeleteBookFromStorage(string fileName)
        {
            var storagePath = _config["Storage:BooksPath"] ?? string.Empty;
            if (string.IsNullOrEmpty(storagePath) || !Directory.Exists(storagePath))
            {
                _logger.LogError($"Failed to delete book file. Can not find storage path.");
                return false;
            }
            var filePath = Path.Combine(storagePath, UserId.ToString(), fileName);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
            return true;
        }

        public async Task<UploadBookFileResultDTO> SaveParsedBookToStorageAsync(int userId, int bookId,
            CompositeNodeDTO data,
            CancellationToken token)
        {
            var bookPath = Path.Combine(string.Empty, userId.ToString(), bookId.ToString());
            if (!Directory.Exists(bookPath))
            {
                Directory.CreateDirectory(bookPath);
            }

            return new UploadBookFileResultDTO(BookStatus.Ready, bookPath);
        }

        public Task<Stream> GetBookAsync(string path, CancellationToken cancellationToken = default) =>
            Task.FromResult<Stream>(File.OpenRead(path));

        public async Task<bool> DeleteParsedBookFromStorage(int bookId, CancellationToken token)
        {
            var storagePath = _config["Storage:ParsedBooksPath"] ?? string.Empty;
            if (string.IsNullOrEmpty(storagePath) || !Directory.Exists(storagePath))
            {
                _logger.LogError($"Failed to delete book file. Can not find storage path.");
                return false;
            }
            var dirPath = Path.Combine(storagePath, UserId.ToString(), bookId.ToString());
            if (Directory.Exists(dirPath))
            {
                Directory.Delete(dirPath, true);
            }
            return true;
        }

        public Task<UploadBookFileResultDTO> SaveImportWordsFileToStorageAsync(string storagePath,
            Stream stream,
            string fileName,
            CancellationToken token = default)
        {
            throw new NotImplementedException();
        }

        Task<UploadImportWordsFileResultDTO> IStorageService.SaveImportWordsFileToStorageAsync(string storagePath,
            Stream stream,
            string fileName,
            CancellationToken token)
        {
            throw new NotImplementedException();
        }

        public Task<Stream> GetParsedBookAsync(string path,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<Stream> GetImportWordsFileAsync(string path,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<bool> DeleteLearningWordsFilesFromStorage(int userId, CancellationToken token)
        {
            throw new NotImplementedException();
        }
    }
}
