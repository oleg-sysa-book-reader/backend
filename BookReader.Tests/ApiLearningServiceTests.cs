using System.Security.Claims;
using AutoMapper;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Business;
using BookReader.Core.Constants;
using BookReader.Core.Enums;
using BookReader.Core.Models.Entities;
using BookReader.Infrastructure.Services.Translations.Providers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

[TestFixture]
public class ApiLearningServiceTests
{
    private Mock<ICacheService> _cache = null!;
    private Mock<ILearningRepository> _learningRepository = null!;
    private Mock<ITranslationRepository> _translationRepository = null!;
    private Mock<IOutboxMessageRepository> _outboxMessageRepository = null!;
    private Mock<IHttpContextAccessor> _httpContextAccessor = null!;
    private ApiLearningService _service = null!;

    [SetUp]
    public void Setup()
    {
        _cache = new Mock<ICacheService>();
        _learningRepository = new Mock<ILearningRepository>();
        _translationRepository = new Mock<ITranslationRepository>();
        _outboxMessageRepository = new Mock<IOutboxMessageRepository>();
        _httpContextAccessor = new Mock<IHttpContextAccessor>();

        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, "1"),
                        new Claim(GeneralConstants.SOURCE_LANG, "en"),
                        new Claim(GeneralConstants.TARGET_LANG, "de")
                    ],
                    "Test"))
        };
        _httpContextAccessor.SetupGet(a => a.HttpContext).Returns(context);

        _service = new ApiLearningService(
            _cache.Object,
            _learningRepository.Object,
            Mock.Of<IExcelService>(),
            new ConfigurationBuilder().Build(),
            Mock.Of<ILogger<ApiLearningService>>(),
            Mock.Of<IEventPublisher>(),
            _httpContextAccessor.Object,
            _translationRepository.Object,
            Mock.Of<IStorageService>(),
            Mock.Of<ITranslationProvider>(),
            _outboxMessageRepository.Object,
            Mock.Of<IMapper>());
    }

    [Test]
    public async Task GetUserVocabulary_WhenCacheIsEmpty_ShouldLoadAndPaginateLearningWords()
    {
        var words = new List<LearningWord>
        {
            CreateLearningWord(2, 2, DateTime.UtcNow.AddMinutes(1)),
            CreateLearningWord(1, 1, DateTime.UtcNow)
        };
        _cache
            .Setup(c => c.GetAsync<List<LearningWord>>(It.IsAny<string>()))
            .ReturnsAsync((List<LearningWord>?)null);
        _learningRepository
            .Setup(r => r.GetLearningWordsWithValues(1, It.IsAny<CancellationToken>(), null))
            .ReturnsAsync(words);

        var result = await _service.GetUserVocabulary(1, 2, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data?.totalCount, Is.EqualTo(2));
        Assert.That(result.Data?.totalPages, Is.EqualTo(2));
        Assert.That(result.Data?.data, Has.Count.EqualTo(1));
        Assert.That(result.Data?.data[0].id, Is.EqualTo(2));
        _cache.Verify(
            c => c.SetAsync(
                It.IsAny<string>(),
                It.Is<List<LearningWord>>(list => list[0].Id == 1 && list[1].Id == 2),
                null),
            Times.Once);
    }

    [Test]
    public async Task DeleteUserLearningWordAsync_WhenWordWasNotFound_ShouldReturnFailure()
    {
        _learningRepository
            .Setup(r => r.DeleteWordAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.DeleteUserLearningWordAsync(10, CancellationToken.None);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Learning word was not found."));
        _cache.Verify(
            c => c.SetAsync(
                It.IsAny<string>(),
                It.IsAny<List<LearningWord>>(),
                It.IsAny<TimeSpan?>()),
            Times.Never);
    }

    [Test]
    public async Task DeleteUserLearningWordAsync_WhenWordWasDeleted_ShouldRefreshCache()
    {
        _learningRepository
            .Setup(r => r.DeleteWordAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _learningRepository
            .Setup(r => r.GetLearningWordsWithValues(1, It.IsAny<CancellationToken>(), null))
            .ReturnsAsync([]);

        var result = await _service.DeleteUserLearningWordAsync(10, CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        _cache.Verify(
            c => c.SetAsync(
                It.IsAny<string>(),
                It.Is<List<LearningWord>>(list => list.Count == 0),
                null),
            Times.Once);
    }

    [Test]
    public async Task LearnWordAsync_WhenWordAlreadyExists_ShouldNotAddDuplicate()
    {
        var translation = CreateTranslation();
        _translationRepository
            .Setup(r => r.GetAsync("en", "de", "hello", It.IsAny<CancellationToken>()))
            .ReturnsAsync(translation);
        _learningRepository
            .Setup(r => r.GetLearningWords(1, It.IsAny<CancellationToken>(), translation.Id))
            .ReturnsAsync([CreateLearningWord(10, translation.Id, DateTime.UtcNow)]);

        var result = await _service.LearnWordAsync("hello", CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        _learningRepository.Verify(
            r => r.AddAsync(
                It.IsAny<LearningWord>(),
                It.IsAny<CancellationToken>(),
                true),
            Times.Never);
    }

    [Test]
    public async Task LearnWordAsync_WhenLearningDataIsAvailable_ShouldAddWordAndSaveChanges()
    {
        var translation = CreateTranslation();
        _translationRepository
            .Setup(r => r.GetAsync("en", "de", "hello", It.IsAny<CancellationToken>()))
            .ReturnsAsync(translation);
        _learningRepository
            .Setup(r => r.GetLearningWords(1, It.IsAny<CancellationToken>(), translation.Id))
            .ReturnsAsync([]);

        var result = await _service.LearnWordAsync("hello", CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        _learningRepository.Verify(
            r => r.AddAsync(
                It.Is<LearningWord>(
                    w => w.UserId == 1 && w.TranslationId == translation.Id),
                It.IsAny<CancellationToken>(),
                true),
            Times.Once);
        _learningRepository.Verify(
            r => r.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
        _outboxMessageRepository.Verify(
            r => r.AddAsync(
                It.IsAny<OutboxMessage>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<bool>()),
            Times.Never);
    }

    [Test]
    public async Task GetLearningDataGenerationStatus_WhenMessageIsUnprocessed_ShouldReturnActive()
    {
        _outboxMessageRepository
            .Setup(r => r.GetByCorrelationIdAsync("correlation-id", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OutboxMessage
            {
                EventType = OutboxMessageType.LearningWordGeneration,
                Payload = "{}",
                CreatedAtUtc = DateTime.UtcNow
            });

        var result = await _service.GetLearningDataGenerationStatus(
            "correlation-id",
            CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Data?.IsActive, Is.True);
    }

    private static LearningWord CreateLearningWord(int id, int translationId, DateTime createdAt)
    {
        return new LearningWord
        {
            Id = id,
            UserId = 1,
            TranslationId = translationId,
            CreatedAt = createdAt,
            Translation = new Translation
            {
                Id = translationId,
                SourceLang = "en",
                TargetLang = "de",
                SourceWord = $"word-{id}",
                WordTranslation = $"translation-{id}",
                IsLearningDataAvailable = true
            }
        };
    }

    private static Translation CreateTranslation()
    {
        return new Translation
        {
            Id = 5,
            SourceLang = "en",
            TargetLang = "de",
            SourceWord = "hello",
            WordTranslation = "hallo",
            IsLearningDataAvailable = true
        };
    }
}
