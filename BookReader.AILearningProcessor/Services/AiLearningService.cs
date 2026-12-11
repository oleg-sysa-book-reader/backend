using AutoMapper;
using BookReader.AILearningProcessor.Abstract;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services.AI;
using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Business;
using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Translation;
using BookReader.Core.Models.Entities;
using Microsoft.AspNetCore.Http;

namespace BookReader.AILearningProcessor.Services
{
    public class AiLearningService : BaseService<AiLearningService>, IAiLearningService
    {
        private readonly ILearningRepository _learningRepository;
        private readonly IWordMeaningRepository _wordMeaningRepository;
        private readonly ITranslationRepository _translationRepository;
        private readonly IPromptProvider _promptProvider;
        private readonly IAIProvider _aiProvider;
        private readonly IMapper _mapper;
        private readonly ITranslationProviderConfiguration _translationProviderConfiguration;

        public AiLearningService(
            ITranslationRepository translationRepository,
            IWordMeaningRepository wordMeaningRepository,
            ITranslationService translationService,
            ILearningRepository learningRepository,
            IConfiguration config,
            ILogger<AiLearningService> logger,
            IAIProvider translationProvider,
            IHttpContextAccessor httpContextAccessor,
            IPromptProvider promptProvider,
            IAIProvider aiProvider,
            IMapper mapper,
            ITranslationProviderConfiguration translationProviderConfiguration) : base(config, logger, httpContextAccessor)
        {

            _translationRepository = translationRepository;
            _learningRepository = learningRepository;
            _translationProviderConfiguration = translationProviderConfiguration;
            _promptProvider = promptProvider;
            _aiProvider = aiProvider;
            _mapper = mapper;
            _wordMeaningRepository = wordMeaningRepository;
        }

        public async Task<ServiceResult<bool>> ImportUserLearningWordsAsync(string blobFileName,
            CancellationToken token)
        {
            return ServiceResult<bool>.Failure("Awaiting recheck logic");
            //try
            //{
            //    var words = _excelService.ReadLearningWords(stream)
            //        .Select(word => word.Trim())
            //        .Where(word => !string.IsNullOrWhiteSpace(word))
            //        .Distinct(StringComparer.OrdinalIgnoreCase)
            //        .ToList();

            //    if (words.Count == 0)
            //        return ServiceResult<bool>.Failure("Can not parse words for import");

            //    var sourceLang = _config["Translation:SourceLang"]!;
            //    var targetLang = _config["Translation:TargetLang"]!;
            //    var duplicateCleanedList = words.GroupBy(w => w.ToLowerInvariant())
            //        .Select(g => g.First())
            //        .ToList();

            //    var existingTranslations = await _translationRepository.GetAllTranslationsByValuesAsync(duplicateCleanedList, token);
            //    var existingTranslationsSet = existingTranslations.Select(t => t.SourceWord).ToHashSet();
            //    var wordsForTranslate = duplicateCleanedList.Except(existingTranslationsSet, StringComparer.OrdinalIgnoreCase).ToList();
            //    var translatedWordsResult = await _translationService.TranslateBatchAsync(wordsForTranslate, token);
            //    var allTranlations = existingTranslations.Union(translatedWordsResult.Data!).ToDictionary(t => t.SourceWord);
            //    var userVocabulary = await _learningRepository.GetLearningWordsWithValues(userId, token);
            //    var vocabularySet = userVocabulary.Select(v => v.SourceValue).ToHashSet(StringComparer.OrdinalIgnoreCase);
            //    var newWordsForLearning = new List<LearningWord>();
            //    foreach (var word in duplicateCleanedList)
            //    {
            //        if (vocabularySet.Contains(word) || !allTranlations.TryGetValue(word, out var toAdd))
            //            continue;

            //        newWordsForLearning.Add(new LearningWord()
            //        {
            //            UserId = userId,
            //            TranslationId = toAdd.Id
            //        });
            //    }

            //    await _learningRepository.AddWordsBatchAsync(newWordsForLearning, token, false);
            //    await _learningRepository.SaveChangesAsync(token);
            //    var updatedListToLearn = await _learningRepository.GetLearningWordsWithValues(userId, token);
            //    var cachekey = CacheExtensions.BuildCacheLearningWordsKey(userId);
            //    await _cacheService.SetAsync(cachekey, updatedListToLearn);
            //    await _eventPublisher.PublishAsync("excel-notifications",
            //            new ExcelImportNotificationEvent(userId, ExcelImportStatus.Success),
            //            CorrelationId,
            //            token);
            //    return ServiceResult<bool>.Success(true);
            //}
            //catch (Exception e)
            //{
            //    var message = "Failed to import words";
            //    await _eventPublisher.PublishAsync("excel-notifications",
            //         new ExcelImportNotificationEvent(userId, ExcelImportStatus.Error, message),
            //         CorrelationId,
            //         token);
            //    _logger.LogError(e, message, userId);
            //    return ServiceResult<bool>.Failure(message);
            //}
        }

        public async Task<ServiceResult<bool>> BuildLearningData(int learningId,
            string sourceLang,
            string targetLang,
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

                await _wordMeaningRepository.AddBatchAsync(toAdd, token, false);
                await _wordMeaningRepository.SaveChangesAsync(token);
                return ServiceResult<bool>.Success(true);
            }
            catch (Exception e)
            {
                _logger.LogError("Cannot translate input string. Error: {message}", e.Message);
                return ServiceResult<bool>.Failure(e.Message);
            }
        }
    }
}
