using AutoMapper;
using BookReader.AILearningProcessor.Abstract;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Abstract.Services.AI;
using BookReader.Core.Business;
using BookReader.Core.Constants;
using BookReader.Core.Enums;
using BookReader.Core.Events;
using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Translation;
using BookReader.Core.Models.Entities;
using Microsoft.AspNetCore.Http;

namespace BookReader.AILearningProcessor.Services
{
    public class AiLearningService : BaseService<AiLearningService>, IAiLearningService
    {
        private readonly ILearningRepository _learningRepository;
        private readonly IOutboxMessageRepository _outboxMessageRepository;
        private readonly IWordMeaningRepository _wordMeaningRepository;
        private readonly ITranslationRepository _translationRepository;
        private readonly IPromptProvider _promptProvider;
        private readonly IAIProvider _aiProvider;
        private readonly IMapper _mapper;
        private readonly ITranslationProviderConfiguration _translationProviderConfiguration;
        private readonly IStorageService _storageService;
        private readonly IExcelService _excelService;
        private readonly IEventPublisher _eventPublisher;
        private const int AiChunkSize = 1;
        private static readonly TimeSpan AiCallDelay = TimeSpan.FromSeconds(5);

        public AiLearningService(
            ITranslationRepository translationRepository,
            IWordMeaningRepository wordMeaningRepository,
            ILearningRepository learningRepository,
            IConfiguration config,
            ILogger<AiLearningService> logger,
            IHttpContextAccessor httpContextAccessor,
            IPromptProvider promptProvider,
            IAIProvider aiProvider,
            IMapper mapper,
            IStorageService storageService,
            IExcelService excelService,
            IEventPublisher eventPublisher,
            IOutboxMessageRepository outboxMessageRepository,
            ITranslationProviderConfiguration translationProviderConfiguration)
            : base(config, logger, httpContextAccessor)
        {

            _translationRepository = translationRepository;
            _learningRepository = learningRepository;
            _translationProviderConfiguration = translationProviderConfiguration;
            _promptProvider = promptProvider;
            _aiProvider = aiProvider;
            _mapper = mapper;
            _wordMeaningRepository = wordMeaningRepository;
            _storageService = storageService;
            _excelService = excelService;
            _eventPublisher = eventPublisher;
            _outboxMessageRepository = outboxMessageRepository;
        }

        public async Task<ServiceResult<bool>> ImportUserLearningWordsAsync(
            int userId, string blobFileName, string? correlationId, CancellationToken token)
        {
            try
            {
                var words = await ReadWordsAsync(blobFileName, token);
                if (words.Count == 0)
                    throw new Exception("Can not parse words for import");

                var translations = await GetOrCreateTranslationsAsync(words, token);

                var learnedIds = (await _learningRepository.GetLearningWords(userId, token))
                    .Select(lw => lw.TranslationId)
                    .ToHashSet();
                var toLearn = translations.Where(t => !learnedIds.Contains(t.Id)).ToList();

                var needMeanings = toLearn.Where(t => !t.IsLearningDataAvailable).ToList();
                var generated = await GenerateMeaningsAsync(needMeanings, token);

                var meaningsToAdd = new List<WordMeaning>();
                foreach (var t in needMeanings)
                {
                    if (!generated.TryGetValue(t.SourceWord, out var dtos) || dtos is null) continue;

                    meaningsToAdd.AddRange(dtos.Select(dto =>
                    {
                        var entity = _mapper.Map<WordMeaning>(dto);
                        entity.TranslationId = t.Id;
                        return entity;
                    }));
                    t.IsLearningDataAvailable = true;
                    t.WordTranslation = dtos.FirstOrDefault()?.WordTranslation ?? string.Empty;
                }

                var learningWords = toLearn
                    .Select(t => new LearningWord { UserId = userId, TranslationId = t.Id, CreatedAt = DateTime.UtcNow })
                    .ToList();

                await _wordMeaningRepository.AddBatchAsync(meaningsToAdd, token, false);
                await _translationRepository.UpdateRangeAsync(needMeanings.Where(t => t.IsLearningDataAvailable), token, false);
                await _learningRepository.AddWordsBatchAsync(learningWords, token, false);
                await _learningRepository.SaveChangesAsync(token);
                await _storageService.DeleteLearningWordsFilesFromStorage(userId, token);
                await MarkImportProcessedAsync(correlationId, token);
                await _eventPublisher.PublishTopicAsync(new ExcelImportNotificationEvent(userId, LearningDataGenerationStatus.Success),
                    correlationId, token);

                return ServiceResult<bool>.Success(true);
            }
            catch (Exception e)
            {
                var message = $"Failed to import words. Message: {e.Message}";
                _logger.LogError(e, "Failed to import words for user {UserId}", userId);
                await MarkImportProcessedAsync(correlationId, token);
                await _eventPublisher.PublishTopicAsync(new ExcelImportNotificationEvent(userId, LearningDataGenerationStatus.Error, message),
                    correlationId, token);
                return ServiceResult<bool>.Failure(message);
            }
        }

        private async Task MarkImportProcessedAsync(
            string? correlationId,
            CancellationToken token)
        {
            var outboxMessage = await _outboxMessageRepository.GetByCorrelationIdAsync(
                correlationId ?? string.Empty,
                token);
            outboxMessage.ProcessedAtUtc = DateTime.UtcNow;
            await _outboxMessageRepository.SaveChangesAsync(token);
        }

        private async Task<List<string>> ReadWordsAsync(string blobFileName, CancellationToken token)
        {
            using var stream = await _storageService.GetImportWordsFileAsync(blobFileName, token);
            return _excelService.ReadLearningWords(stream)
                .Select(w => w.Trim())
                .Where(w => !string.IsNullOrWhiteSpace(w))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private async Task<List<Translation>> GetOrCreateTranslationsAsync(
            List<string> words, CancellationToken token)
        {
            var sourceLang = _config["Translation:SourceLang"]!;
            var targetLang = _config["Translation:TargetLang"]!;

            var existing = await _translationRepository.GetAllTranslationsByValuesAsync(words, token);
            var map = existing
                .GroupBy(t => t.SourceWord, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var toAdd = words
                .Where(w => !map.ContainsKey(w))
                .Select(w => new Translation
                {
                    SourceWord = w,
                    SourceLang = sourceLang,
                    TargetLang = targetLang,
                    CreatedAt = DateTime.UtcNow,
                    IsLearningDataAvailable = false,
                    WordTranslation = string.Empty
                })
                .ToList();

            if (toAdd.Count > 0)
                await _translationRepository.AddTranslationBatchAsync(toAdd, token); 

            return existing.Concat(toAdd).ToList();
        }

        private async Task<Dictionary<string, List<WordMeaningDTO>>> GenerateMeaningsAsync(
            IReadOnlyCollection<Translation> translations, CancellationToken token)
        {
            var result = new Dictionary<string, List<WordMeaningDTO>>(StringComparer.OrdinalIgnoreCase);
            if (translations.Count == 0) return result;

            var settings = _translationProviderConfiguration.GetActiveSettings();
            var sourceLang = _config["Translation:SourceLang"]!;
            var targetLang = _config["Translation:TargetLang"]!;

            var chunks = translations.Select(t => t.SourceWord).Chunk(AiChunkSize).ToList();
            for (var i = 0; i < chunks.Count; i++)
            {
                var wordsLine = string.Join(",", chunks[i]);
                var prompt = await _promptProvider.GetPromptAsync("LearningWordsList",
                    settings.PromptVersion,
                    p => p.Replace("{{words}}", wordsLine)
                          .Replace("{{sourceLanguage}}", sourceLang)
                          .Replace("{{targetLanguage}}", targetLang),
                    token);

                var res = await _aiProvider.GenerateAsync<Dictionary<string, List<WordMeaningDTO>>>(prompt, token);
                if (res is not null)
                    foreach (var (key, value) in res)
                        result[key] = value;

                if (i < chunks.Count - 1)
                    await Task.Delay(AiCallDelay, token);
            }
            return result;
        }

        public async Task<ServiceResult<bool>> BuildLearningData(int learningId,
            string sourceLang,
            string targetLang,
            int userId,
            string? correlationId,
            CancellationToken token)
        {
            try
            {
                var learningModel = await _learningRepository.GetByIdAsync<LearningWord>(learningId, token);
                var translation = await _translationRepository.GetByIdAsync<Translation>(learningModel.TranslationId, token);
                if (translation == null)
                    throw new InvalidOperationException($"Translation for id '{learningModel.TranslationId}' not found in the database.");

                var settings = _translationProviderConfiguration.GetActiveSettings();
                var prompt = await _promptProvider.GetPromptAsync("LearningModel",
                    settings.PromptVersion,
                    (p) =>
                    {
                        p = p.Replace("{{word}}", translation.SourceWord)
                            .Replace("{{sourceLanguage}}", sourceLang)
                            .Replace("{{targetLanguage}}", targetLang);
                        return p;
                    }, token);
                var res = await _aiProvider.GenerateAsync<WordTranslationResponseDTO>(prompt, token);
                var toAdd = new List<WordMeaning>();

                foreach (var meaning in res.Meanings)
                {
                    meaning.TranslationId = translation.Id;
                    toAdd.Add(_mapper.Map<WordMeaning>(meaning));
                }
                translation.IsLearningDataAvailable = true;
                await _wordMeaningRepository.AddBatchAsync(toAdd, token, false);
                var outboxMessage = await _outboxMessageRepository.GetByCorrelationIdAsync(correlationId ?? string.Empty, token);
                outboxMessage.ProcessedAtUtc = DateTime.UtcNow;
                await _wordMeaningRepository.SaveChangesAsync(token);
                await _eventPublisher.SendQueueAsync(QueueNames.LEARNING_DATA_GENERATION_NOTIFICATION,
                    new LearningWordNotificationEvent(userId, LearningDataGenerationStatus.Success),
                    correlationId, token);
                return ServiceResult<bool>.Success(true);
            }
            catch (Exception e)
            {
                _logger.LogError("Cannot translate input string. Error: {message}", e.Message);
                await _eventPublisher.SendQueueAsync(QueueNames.LEARNING_DATA_GENERATION_NOTIFICATION,
                   new LearningWordNotificationEvent(userId, LearningDataGenerationStatus.Error),
                   correlationId, token);
                return ServiceResult<bool>.Failure(e.Message);
            }
        }
    }
}
