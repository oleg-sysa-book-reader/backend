using BookReader.AILearningProcessor.Services;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Abstract.Services.AI;
using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Business;
using BookReader.Core.Models.ConfigurationOptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;

[TestFixture]
public class AiLearningServiceTests
{
    [Test]
    public async Task ImportUserLearningWords_WhenFileHasNoWords_ShouldReturnFailureAndNotifyError()
    {
        var storage = new Mock<IStorageService>();
        storage.Setup(s => s.GetImportWordsFileAsync("words.xlsx", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream());
        var excel = new Mock<IExcelService>();
        excel.Setup(e => e.ReadLearningWords(It.IsAny<Stream>())).Returns([]);
        var outbox = new Mock<IOutboxMessageRepository>();
        outbox.Setup(r => r.GetByCorrelationIdAsync("correlation", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BookReader.Core.Models.Entities.OutboxMessage());
        var publisher = new Mock<IEventPublisher>();
        var service = new AiLearningService(
            Mock.Of<ITranslationRepository>(),
            Mock.Of<IWordMeaningRepository>(),
            Mock.Of<ILearningRepository>(),
            new ConfigurationBuilder().Build(),
            Mock.Of<Microsoft.Extensions.Logging.ILogger<AiLearningService>>(),
            Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>(),
            Mock.Of<IPromptProvider>(),
            Mock.Of<IAIProvider>(),
            Mock.Of<AutoMapper.IMapper>(),
            storage.Object,
            excel.Object,
            publisher.Object,
            outbox.Object,
            new TranslationProviderConfiguration(Options.Create(new TranslationOptions
            {
                ActiveProvider = "test",
                Providers = new Dictionary<string, TranslationProviderSettings>
                {
                    ["test"] = new() { BaseUrl = "", ModelName = "", PromptVersion = "v1", SecretKey = "" }
                }
            })));

        var result = await service.ImportUserLearningWordsAsync(5, "words.xlsx", "correlation", CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Can not parse words for import"));
        publisher.Verify(p => p.PublishTopicAsync(It.IsAny<BookReader.Core.Events.ExcelImportNotificationEvent>(),
            "correlation", It.IsAny<CancellationToken>()), Times.Once);
        outbox.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
