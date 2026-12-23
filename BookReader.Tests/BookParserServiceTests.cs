using BookReader.BookProcessor.Services;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Enums;
using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.Entities;
using Microsoft.Extensions.Configuration;
using Moq;

[TestFixture]
public class BookParserServiceTests
{
    [Test]
    public async Task ParseBook_WhenParserSucceeds_ShouldPersistReadyBook()
    {
        var repository = new Mock<IBookRepository>();
        var parser = new Mock<IParser>();
        var storage = new Mock<IStorageService>();
        var book = new Book
        {
            Id = 4,
            UserId = 2,
            OriginalFileName = "book.epub",
            StoragePath = "raw/book.epub",
            Status = BookStatus.CreatedMetadata
        };
        repository.Setup(r => r.GetByIdAsync<Book>(4, It.IsAny<CancellationToken>())).ReturnsAsync(book);
        parser.SetupGet(p => p.Extension).Returns(BookExtension.epub);
        parser.Setup(p => p.ParseFile(book.StoragePath)).ReturnsAsync(new CompositeNodeDTO
        {
            NodeType = TextNodeType.Chapter
        });
        storage.Setup(s => s.SaveParsedBookToStorageAsync(2, 4, It.IsAny<CompositeNodeDTO>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UploadBookFileResultDTO(BookStatus.Ready, "parsed/book.json"));
        var service = CreateService(repository, storage, [parser.Object]);

        var result = await service.ParseBook(2, 4, "correlation", CancellationToken.None);

        Assert.That(result, Is.True);
        Assert.That(book.Status, Is.EqualTo(BookStatus.Ready));
        Assert.That(book.ParsedFilesPath, Is.EqualTo("parsed/book.json"));
        repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Test]
    public async Task ParseBook_WhenBookDoesNotExist_ShouldReturnFalseAndPublishFailure()
    {
        var repository = new Mock<IBookRepository>();
        repository.Setup(r => r.GetByIdAsync<Book>(4, It.IsAny<CancellationToken>())).ReturnsAsync((Book?)null);
        var storage = new Mock<IStorageService>();
        var publisher = new Mock<BookReader.Core.Abstract.Events.IEventPublisher>();
        var service = CreateService(repository, storage, Array.Empty<IParser>(), publisher);

        var result = await service.ParseBook(2, 4, "correlation", CancellationToken.None);

        Assert.That(result, Is.False);
        publisher.Verify(p => p.SendQueueAsync(
            It.IsAny<string>(), It.Is<BookReader.Core.Events.BookNotificationEvent>(e => e.Status == BookStatus.Failed),
            "correlation", It.IsAny<CancellationToken>()), Times.Once);
    }

    private static BookParserService CreateService(
        Mock<IBookRepository> repository,
        Mock<IStorageService> storage,
        IEnumerable<IParser> parsers,
        Mock<BookReader.Core.Abstract.Events.IEventPublisher>? publisher = null)
    {
        return new BookParserService(
            storage.Object,
            repository.Object,
            new ConfigurationBuilder().Build(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<BookParserService>>(),
            parsers,
            (publisher ?? new Mock<BookReader.Core.Abstract.Events.IEventPublisher>()).Object,
            Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>());
    }
}
