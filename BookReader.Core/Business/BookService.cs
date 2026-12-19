using System.Text.Json;
using AngleSharp.Dom;
using AutoMapper;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Business;
using BookReader.Core.Constants;
using BookReader.Core.Enums;
using BookReader.Core.Events;
using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookReader.Core.Services
{
    public class BookService : BaseService<BookService>, IBookService
    {
        private readonly IBookRepository _bookRepository;
        private readonly IStorageService _storageService;
        private readonly IEventPublisher _eventPublisher;
        private readonly IMapper _mapper;
        private readonly IOutboxMessageRepository _outboxMessageRepository;
        public BookService(IBookRepository bookRepository,
            IStorageService storageService,
            IEventPublisher eventPublisher,
            IConfiguration config,
            IOutboxMessageRepository outboxMessageRepository,
            ILogger<BookService> logger,
            IMapper mapper,
            IHttpContextAccessor accessor) : base(config, logger, accessor)
        {
            _bookRepository = bookRepository;
            _storageService = storageService;
            _eventPublisher = eventPublisher;
            _outboxMessageRepository = outboxMessageRepository;
            _mapper = mapper;
        }
        public async Task<ServiceResult<UploadBookResultDTO>> UploadAsync(Stream stream,
            UploadBookDetailsDTO details,
            CancellationToken token)
        {
            try
            {
                _logger.LogInformation("[BOOKPROCESSOR.API] Started adding new book. FileName: {FileName}", details.FileName);
                var isValidFile = await ValidateUploadBookModel(details, token);
                if (!isValidFile)
                {
                    const string message = "Cannot upload file. Invalid file details.";

                    _logger.LogError(
                        "{Message} FileName: {FileName}",
                        message,
                        details.FileName);

                    return ServiceResult<UploadBookResultDTO>.Failure(message);
                }
                var storageRootPath = _config["Storage:BooksPath"] ??
                    throw new Exception("Storage:BooksPath is not configured");

                var savingResult = await _storageService.SaveBookToStorageAsync(storageRootPath,
                    stream,
                    details.FileName, token);
                if (savingResult.Status == BookStatus.Failed)
                {
                    _logger.LogError(
                        "Cannot upload raw file {FileName}. Issue with file storage.",
                        details.FileName);
                    throw new InvalidOperationException(
                        $"Cannot upload raw file {details.FileName}. Issue with file storage.");
                }
                else
                {
                    _logger.LogInformation("[BOOKPROCESSOR.API] Saved book file. FileName: {FileName}", details.FileName);
                    await _eventPublisher.SendQueueAsync(QueueNames.BOOK_NOTIFICATIONS,
                        new BookNotificationEvent(details.UserId,
                        0,
                        BookStatus.SavedToStorage),
                        CorrelationId,
                        token);
                }

                var newBook = new Book()
                {
                    OriginalFileName = details.FileName,
                    CreatedAtUtc = DateTime.UtcNow,
                    FileSize = details.FileSize,
                    Status = BookStatus.CreatedMetadata,
                    UserId = details.UserId,
                    StoragePath = savingResult.Path,
                    Title = details.Title,
                    Author = details.Author
                };
                await _bookRepository.AddAsync(newBook, token);
                _logger.LogInformation("[BOOKPROCESSOR.API] Saved metadata to database. Book ID: {BookId}", newBook.Id);
                await _eventPublisher.SendQueueAsync(QueueNames.BOOK_PROCESSING,
                    new BookProcessingEvent(details.UserId, newBook.Id),
                    CorrelationId,
                    token);
                await _eventPublisher.SendQueueAsync(QueueNames.BOOK_NOTIFICATIONS,
                    new BookNotificationEvent(details.UserId, newBook.Id, newBook.Status),
                    CorrelationId,
                    token);

                return ServiceResult<UploadBookResultDTO>.Success(new UploadBookResultDTO(newBook, newBook.Status));
            }
            catch (Exception e)
            {
                await _storageService.DeleteBookFromStorage(details.FileName);
                var message = $"Failed to upload book file. Exception: {e.Message}";
                _logger.LogError(message);
                await _eventPublisher.SendQueueAsync(QueueNames.BOOK_NOTIFICATIONS, new BookNotificationEvent(details.UserId,
                    0,
                    BookStatus.Failed,
                    e.Message),
                    CorrelationId, token);
                return ServiceResult<UploadBookResultDTO>.Failure(message);
            }
        }

        public async Task<ServiceResult<IEnumerable<BookDTO>>> GetByUserIdAsync(int userId, CancellationToken token)
        {
            try
            {
                _logger.LogInformation("Getting books by user id. Test log. UserId: {UserId}", userId);
                var res = await _bookRepository.GetByUserIdAsync(userId, token);
                var books = res.Select(b => _mapper.Map<BookDTO>(b)).ToList();
                return ServiceResult<IEnumerable<BookDTO>>.Success(books);
            }
            catch (Exception e)
            {
                return ServiceResult<IEnumerable<BookDTO>>.Failure($"Failed to get books for user {userId}. Exception: {e.Message}");
            }
        }

        public async Task<ServiceResult<Book?>> GetBookByUserAndFileNameAsync(int userId,
            string fileName,
            CancellationToken token)
        {
            try
            {
                var res = await _bookRepository.GetByUserAndFileNameAsync(userId, fileName, token);
                return ServiceResult<Book?>.Success(res);
            }
            catch (Exception e)
            {
                return ServiceResult<Book?>.Failure($"Failed to get books for user {userId}. Exception: {e.Message}");
            }
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int userId, int bookId, CancellationToken token)
        {
            try
            {
                var book = await _bookRepository.GetByIdAsync<Book>(bookId, token);
                if (book == null)
                    return ServiceResult<bool>.Failure($"Cannot find book Id:{bookId}");

                book.Deleted = true;
                var payload = new BookDeletedPayloadDTO(userId, bookId, book.OriginalFileName);

                var outboxMessage = new OutboxMessage()
                {
                    CreatedAtUtc = DateTime.UtcNow,
                    Payload = JsonSerializer.Serialize(payload),
                    EventType = OutboxMessageType.BookDeleted,
                    CorrelationId = CorrelationId
                };

                await _outboxMessageRepository.AddAsync(outboxMessage, token, false);
                await _bookRepository.SaveChangesAsync(token);

                return ServiceResult<bool>.Success(true);
            }
            catch (Exception ex)
            {
                var message = $"Cannot delete book. Id: {bookId}";
                _logger.LogError(ex, message);
                return ServiceResult<bool>.Failure(message);
            }
        }

        private async Task<bool> ValidateUploadBookModel(UploadBookDetailsDTO details, CancellationToken token)
        {
            if (details.UserId == 0)
                return false;

            var existingBook = await GetBookByUserAndFileNameAsync(details.UserId, details.FileName, token);
            if (existingBook.Data != null)
                return false;
            var availableExtensions = _config.GetSection("BookExtensions").Get<List<string>>() ?? new List<string>();
            var fileExtension = Path.GetExtension(details.FileName);
            if (!availableExtensions.Contains(fileExtension))
                return false;
            var maxFileSize = _config.GetValue<long>("MaxFileSize");
            if (details.FileSize > maxFileSize)
                return false;

            return true;
        }

    }
}
