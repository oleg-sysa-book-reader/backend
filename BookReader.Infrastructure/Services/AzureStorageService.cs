using System.Text;
using System.Text.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Business;
using BookReader.Core.Enums;
using BookReader.Core.Models.ConfigurationOptions;
using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.DTO.Learning;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BookReader.Infrastructure.Services
{
    public class AzureStorageService : BaseService<AzureStorageService>, IStorageService
    {
        private readonly BlobContainerClient _booksContainer;
        private readonly BlobContainerClient _parsedBooksContainer;
        private readonly BlobContainerClient _importWordsFilesContainer;

        public AzureStorageService(IOptions<AzureStorageOptions> options,
            IConfiguration configuration,
            ILogger<AzureStorageService> logger,
            IHttpContextAccessor accessor) : base(configuration, logger, accessor)
        {
            var settings = options.Value;
            var serviceClient = new BlobServiceClient(settings.ConnectionString);

            _booksContainer = serviceClient.GetBlobContainerClient(settings.BooksContainer);
            _parsedBooksContainer = serviceClient.GetBlobContainerClient(settings.ParsedBooksContainer);
            _importWordsFilesContainer = serviceClient.GetBlobContainerClient(settings.ImportWordsFilesContainer);
        }

        public async Task<bool> DeleteBookFromStorage(string fileName)
        {
            var virtualFilePath = $"{UserId}/{fileName}";
            var blobClient = _booksContainer.GetBlobClient(virtualFilePath);
            await blobClient.DeleteIfExistsAsync();
            return true;
        }

        public async Task<bool> DeleteLearningWordsFilesFromStorage(int userId, CancellationToken token)
        {
            
            var blobClient = _importWordsFilesContainer.GetBlobClient(userId.ToString());
            await blobClient.DeleteIfExistsAsync();
            return true;
        }

        public async Task<bool> DeleteParsedBookFromStorage(int bookId, CancellationToken token)
        {
            var virtualFilePath = $"{UserId}/{bookId}";
            var chaptersBlobs = _parsedBooksContainer.GetBlobsAsync(
                traits: BlobTraits.None,
                states: BlobStates.None,
                prefix: virtualFilePath,
                cancellationToken: token);
            await foreach (var blob in chaptersBlobs)
            {
                await _parsedBooksContainer.DeleteBlobIfExistsAsync(blob.Name);
            }

            return true;
        }

        public async Task<Stream> GetBookAsync(string path, CancellationToken cancellationToken = default)
        {
            var blobClient = _booksContainer.GetBlobClient(path);
            return await blobClient.OpenReadAsync(cancellationToken: cancellationToken);
        }

        public async Task<Stream> GetImportWordsFileAsync(string path, CancellationToken cancellationToken = default)
        {
            var blobClient = _importWordsFilesContainer.GetBlobClient(path);
            return await blobClient.OpenReadAsync(cancellationToken: cancellationToken);
        }

        public async Task<Stream> GetParsedBookAsync(string path, CancellationToken cancellationToken = default)
        {
            var blobClient = _parsedBooksContainer.GetBlobClient(path);
            return await blobClient.OpenReadAsync(cancellationToken: cancellationToken);
        }

        public async Task<UploadBookFileResultDTO> SaveBookToStorageAsync(string storagePath,
            Stream stream,
            string fileName,
            CancellationToken token = default)
        {
            var virtualFilePath = $"{UserId}/{fileName}";
            var blobClient = _booksContainer.GetBlobClient(virtualFilePath);
            var res = await blobClient.UploadAsync(stream, overwrite: false, cancellationToken: token);
            return new UploadBookFileResultDTO(BookStatus.SavedToStorage, virtualFilePath);
        }

        public async Task<UploadImportWordsFileResultDTO> SaveImportWordsFileToStorageAsync(string storagePath,
            Stream stream,
            string filePath,
            CancellationToken token = default)
        {
            var blobClient = _importWordsFilesContainer.GetBlobClient(filePath);
            var res = await blobClient.UploadAsync(stream, overwrite: false, cancellationToken: token);
            return new UploadImportWordsFileResultDTO(true, filePath);
        }

        public async Task<UploadBookFileResultDTO> SaveParsedBookToStorageAsync(int userId, int bookId,
            CompositeNodeDTO data,
            CancellationToken token = default)
        {
            var path = Path.Combine(userId.ToString(), bookId.ToString());
            try
            {
                var filePath = $"{path}.json";
                await using var stream = new MemoryStream();

                await JsonSerializer.SerializeAsync(
                    stream,
                    data,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true
                    },
                    token);
                stream.Position = 0;
                var blobClient = _parsedBooksContainer.GetBlobClient(filePath);
                var res = await blobClient.UploadAsync(stream, overwrite: false, cancellationToken: token);

                return new UploadBookFileResultDTO(BookStatus.SavedToStorage, filePath);
            }
            catch (Exception)
            {
                throw;
            }
        }
    }
}
