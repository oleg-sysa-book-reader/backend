using AutoMapper;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Enums;
using BookReader.Core.Events;
using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.Entities;
using BookReader.Core.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

[TestFixture]
public class BookServiceTests
{
    private Mock<IBookRepository> _repository = null!;
    private Mock<IStorageService> _storage = null!;
    private Mock<ILogger<BookService>> _logger = null!;
    private Mock<IEventPublisher> _publisher = null!;
    private Mock<IHttpContextAccessor> _accessor = null!;
    private Mock<IOutboxMessageRepository> _outboxMessageRepo = null!;
    private Mock<IMapper> _mapper = null!;
    private BookService _service = null!;

    [SetUp]
    public void Setup()
    {
        _repository = new Mock<IBookRepository>();
        _storage = new Mock<IStorageService>();
        _logger = new Mock<ILogger<BookService>>();
        _publisher = new Mock<IEventPublisher>();
        _accessor = new Mock<IHttpContextAccessor>();
        _outboxMessageRepo = new Mock<IOutboxMessageRepository>();
        _mapper = new Mock<IMapper>();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:BooksPath"] = "books",
                ["MaxFileSize"] = "1000",
                ["BookExtensions:0"] = ".pdf"
            })
            .Build();

        _service = new BookService(
            _repository.Object,
            _storage.Object,
            _publisher.Object,
            configuration,
            _outboxMessageRepo.Object,
            _logger.Object,
            _mapper.Object,
            _accessor.Object);
    }

    [Test]
    public async Task UploadAsync_WhenFileDetailsAreInvalid_ShouldReturnFailure()
    {
        using var stream = new MemoryStream();
        var details = new UploadBookDetailsDTO("book.pdf", "TestTitle", "TestAuthor", 0, 0);

        var result = await _service.UploadAsync(stream, details, CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Data, Is.Null);
        _storage.Verify(
            s => s.SaveBookToStorageAsync(
                It.IsAny<string>(),
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UploadAsync_WhenStorageFails_ShouldDeleteFileAndReturnFailure()
    {
        using var stream = new MemoryStream();
        var details = CreateValidDetails();
        _repository
            .Setup(r => r.GetByUserAndFileNameAsync(details.UserId, details.FileName, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);
        _storage
            .Setup(s => s.SaveBookToStorageAsync(
                "books",
                stream,
                details.FileName,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UploadBookFileResultDTO(BookStatus.Failed, string.Empty));

        var result = await _service.UploadAsync(stream, details, CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Cannot upload raw file"));
        _storage.Verify(s => s.DeleteBookFromStorage(details.FileName), Times.Once);
        _publisher.Verify(
            p => p.SendQueueAsync(
                It.IsAny<string>(),
                It.IsAny<BookNotificationEvent>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UploadAsync_WhenBookIsSaved_ShouldAddMetadataAndPublishProcessingEvents()
    {
        using var stream = new MemoryStream();
        var details = CreateValidDetails();
        _repository
            .Setup(r => r.GetByUserAndFileNameAsync(details.UserId, details.FileName, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);
        _storage
            .Setup(s => s.SaveBookToStorageAsync(
                "books",
                stream,
                details.FileName,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UploadBookFileResultDTO(BookStatus.SavedToStorage, "stored/book.pdf"));

        var result = await _service.UploadAsync(stream, details, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data?.Status, Is.EqualTo(BookStatus.CreatedMetadata));
        _repository.Verify(
            r => r.AddAsync(
                It.Is<Book>(b =>
                    b.OriginalFileName == details.FileName &&
                    b.StoragePath == "stored/book.pdf" &&
                    b.UserId == details.UserId),
                It.IsAny<CancellationToken>(),
                true),
            Times.Once);
        _publisher.Verify(
            p => p.SendQueueAsync(
                It.IsAny<string>(),
                It.IsAny<BookProcessingEvent>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _publisher.Verify(
            p => p.SendQueueAsync(
                It.IsAny<string>(),
                It.IsAny<BookNotificationEvent>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Test]
    public async Task DeleteAsync_WhenBookDoesNotExist_ShouldReturnFailure()
    {
        _repository
            .Setup(r => r.GetByIdAsync<Book>(10, It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<Book>(null!));

        var result = await _service.DeleteAsync(1, 10, CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Cannot find book"));
        _outboxMessageRepo.Verify(
            r => r.AddAsync(
                It.IsAny<OutboxMessage>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<bool>()),
            Times.Never);
    }

    [Test]
    public async Task DeleteAsync_WhenBookExists_ShouldMarkDeletedAndAddOutboxMessage()
    {
        var book = CreateBook();
        _repository
            .Setup(r => r.GetByIdAsync<Book>(book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        var result = await _service.DeleteAsync(1, book.Id, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(book.Deleted, Is.True);
        _outboxMessageRepo.Verify(
            r => r.AddAsync(
                It.Is<OutboxMessage>(
                    m => m.EventType == OutboxMessageType.BookDeleted &&
                         m.Payload.Contains(book.Id.ToString())),
                It.IsAny<CancellationToken>(),
                false),
            Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static UploadBookDetailsDTO CreateValidDetails()
    {
        return new UploadBookDetailsDTO("book.pdf", "TestTitle", "TestAuthor", 100, 1);
    }

    private static Book CreateBook()
    {
        return new Book
        {
            Id = 10,
            UserId = 1,
            OriginalFileName = "book.pdf",
            Title = "TestTitle",
            Author = "TestAuthor",
            StoragePath = "stored/book.pdf",
            Status = BookStatus.CreatedMetadata
        };
    }
}
