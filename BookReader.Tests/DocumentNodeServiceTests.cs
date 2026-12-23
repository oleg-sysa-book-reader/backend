using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Business;
using BookReader.Core.Enums;
using BookReader.Core.Models.DTO.Books;
using BookReader.Core.Models.Entities;
using Microsoft.Extensions.Configuration;
using Moq;

[TestFixture]
public class DocumentNodeServiceTests
{
    [Test]
    public async Task GetPageContentAsync_WhenBookIsCached_ShouldRenderPageAndUpdateBookmark()
    {
        var cache = new Mock<ICacheService>();
        var repository = new Mock<IBookRepository>();
        var state = new BookStateDTO
        {
            BookId = 3,
            NumberOfPages = 1,
            Pages = new Dictionary<int, BookPageDTO>
            {
                [1] = new()
                {
                    Number = 1,
                    Paragraphs =
                    [
                        new CompositeNodeDTO
                        {
                            NodeType = TextNodeType.Paragraph,
                            Children =
                            [
                                new TextNodeDTO { NodeType = TextNodeType.Word, Value = "hello" }
                            ]
                        }
                    ]
                }
            }
        };
        cache.Setup(c => c.GetAsync<BookStateDTO>(It.IsAny<string>())).ReturnsAsync(state);
        repository.Setup(r => r.GetByIdAsync<Book>(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Book
            {
                Id = 3,
                UserId = 7,
                OriginalFileName = "book.epub",
                StoragePath = "books/book.epub",
                Status = BookStatus.Ready,
                Bookmark = 0
            });
        var service = new DocumentNodeService(
            Mock.Of<IStorageService>(),
            cache.Object,
            repository.Object,
            new ConfigurationBuilder().Build(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<DocumentNodeService>>(),
            Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>());

        var result = await service.GetPageContentAsync(7, 3, 1, false, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data!.CurrentPageNumber, Is.EqualTo(1));
        Assert.That(result.Data.Content, Does.Contain("hello"));
        Assert.That(result.Data.IsLastPage, Is.True);
        repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        cache.Verify(c => c.SetAsync(It.IsAny<string>(), state, null), Times.Once);
    }

    [Test]
    public async Task GetPageContentAsync_WhenBookIsMissing_ShouldReturnFailure()
    {
        var cache = new Mock<ICacheService>();
        var repository = new Mock<IBookRepository>();
        cache.Setup(c => c.GetAsync<BookStateDTO>(It.IsAny<string>()))
            .ReturnsAsync((BookStateDTO?)null);
        repository.Setup(r => r.GetByIdAsync<Book>(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);
        var service = new DocumentNodeService(
            Mock.Of<IStorageService>(),
            cache.Object,
            repository.Object,
            new ConfigurationBuilder().Build(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<DocumentNodeService>>(),
            Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>());

        var result = await service.GetPageContentAsync(7, 3, 1, false, CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Cannot find book"));
    }
}
