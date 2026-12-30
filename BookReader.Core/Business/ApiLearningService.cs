using System.Text.Json;
using AutoMapper;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Constants;
using BookReader.Core.Enums;
using BookReader.Core.Events;
using BookReader.Core.Extensions;
using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Learning;
using BookReader.Core.Models.DTO.Translation;
using BookReader.Core.Models.Entities;
using BookReader.Infrastructure.Services.Translations.Providers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
namespace BookReader.Core.Business
{
    public class ApiLearningService : BaseService<ApiLearningService>, IApiLearningService
    {
        private readonly ILearningRepository _learningRepository;
        private readonly ITranslationRepository _translationRepository;
        private readonly ICacheService _cacheService;
        private readonly IExcelService _excelService;
        private readonly IEventPublisher _eventPublisher;
        private readonly IMapper _mapper;
        private readonly IStorageService _storageService;
        private readonly ITranslationProvider _translationProvider;
        private readonly IOutboxMessageRepository _outboxMessageRepository;

        public ApiLearningService(ICacheService cacheService,
            ILearningRepository learningRepository,
            IExcelService excelService,
            IConfiguration config,
            ILogger<ApiLearningService> logger,
            IEventPublisher eventPublisher,
            IHttpContextAccessor httpContextAccessor,
            ITranslationRepository translationRepository,
            IStorageService storageService,
            ITranslationProvider translationProvider,
            IOutboxMessageRepository outboxMessageRepository,
            IMapper mapper) : base(config, logger, httpContextAccessor)
        {
            _cacheService = cacheService;
            _learningRepository = learningRepository;
            _excelService = excelService;
            _eventPublisher = eventPublisher;
            _mapper = mapper;
            _translationRepository = translationRepository;
            _storageService = storageService;
            _translationProvider = translationProvider;
            _outboxMessageRepository = outboxMessageRepository;
        }

        public async Task<ServiceResult<LearningWordsExportResultDTO>> ExportUserLearningWordsAsync(CancellationToken token)
        {
            var words = await _learningRepository.GetLearningWordsWithValues(UserId, token);
            var exportData = words.Select(w=> {

                return new LearningWordModelDTO
                {
                    LearningId = w.Id,
                    UserId = w.UserId,
                    TranslationId = w.TranslationId,
                    Source = w.Translation.SourceWord,
                    Meanings = _mapper.Map<List<WordMeaningDTO>>(w.Translation.Meanings)
                };
            }).ToList();
            using var stream = _excelService.ExportLearningWords(exportData);
            using var resultStream = new MemoryStream();
            stream.CopyTo(resultStream);
            var result = new LearningWordsExportResultDTO(resultStream.ToArray());
            return ServiceResult<LearningWordsExportResultDTO>.Success(result);
        }

        public async Task<ServiceResult<bool>> ImportUserLearningWordsAsync(Stream fileStream,
            CancellationToken token)
        {
            var storageImportWordsPath = _config["Storage:ImportWordsPath"] ??
                   throw new Exception("Storage:ImportWordsPath is not configured");
            var fileName = Path.Combine(UserId.ToString(), $"import-{DateTime.UtcNow}");
            var savingResult = await _storageService.SaveImportWordsFileToStorageAsync(storageImportWordsPath,
                fileStream,
                fileName,
                token);
            if (savingResult.Success)
            {
                var outboxMessage = new OutboxMessage()
                {
                    CreatedAtUtc = DateTime.UtcNow,
                    Payload = JsonSerializer.Serialize(fileName),
                    EventType = OutboxMessageType.AiImportWords,
                    CorrelationId = CorrelationId
                };

                await _outboxMessageRepository.AddAsync(outboxMessage, token);

                await _eventPublisher.SendQueueAsync(QueueNames.IMPORT_LEARNING_WORDS, new AiImportWordsEvent(UserId, fileName),
                        CorrelationId, token);
            }
           
            return ServiceResult<bool>.Success(true);
        }

        public async Task<ServiceResult<bool>> DeleteUserLearningWordAsync(int learningWordId, CancellationToken token)
        {
            var deleted = await _learningRepository.DeleteWordAsync(UserId, learningWordId, token);
            if (!deleted)
                return ServiceResult<bool>.Failure("Learning word was not found.");

            var updatedVocabulary = await _learningRepository.GetLearningWordsWithValues(UserId, token);
            var cacheKey = CacheExtensions.BuildCacheLearningWordsKey(UserId);
            await _cacheService.SetAsync(cacheKey, updatedVocabulary);

            return ServiceResult<bool>.Success(true);
        }

        public async Task<ServiceResult<bool>> LearnWordAsync(string word, CancellationToken token)
        {
            var translation = await _translationRepository.GetAsync(SourceLanguage, TargetLanguage, word, token);
            if(translation == null)
                throw new Exception($"Translation for word '{word}' not found in the database.");

            var learningModel = await _learningRepository.GetLearningWords(UserId, token, translation.Id);
            if (!learningModel.IsNullOrEmpty())
                return ServiceResult<bool>.Success(true);

            var newLearningModel = new LearningWord
            {
                UserId = UserId,
                TranslationId = translation.Id,
                CreatedAt = DateTime.UtcNow
            };
            await _learningRepository.AddAsync(newLearningModel, token);
            if (!translation.IsLearningDataAvailable)
            {
                var outboxMessage = new OutboxMessage()
                {
                    CreatedAtUtc = DateTime.UtcNow,
                    Payload = JsonSerializer.Serialize(newLearningModel),
                    EventType = OutboxMessageType.LearningWordGeneration,
                    CorrelationId = CorrelationId,
                };

                await _outboxMessageRepository.AddAsync(outboxMessage, token, false);

                await _eventPublisher.SendQueueAsync(QueueNames.AI_LEARNING_PROCESSING,
                    new AiLearningWordEvent(newLearningModel.Id, UserId, SourceLanguage, TargetLanguage),
                    CorrelationId,
                    token);
            }
            await _learningRepository.SaveChangesAsync(token);
            var updatedVocabulary = await _learningRepository.GetLearningWordsWithValues(UserId, token);
            var cacheKey = CacheExtensions.BuildCacheLearningWordsKey(UserId);
            await _cacheService.SetAsync(cacheKey, updatedVocabulary);
            return ServiceResult<bool>.Success(true);
        }

        public async Task<ServiceResult<LearningWordsResultDTO>> GetUserVocabulary(int pageSize,
           int pageNumber,
           CancellationToken token)
        {
            var cachekey = CacheExtensions.BuildCacheLearningWordsKey(UserId);
            var cached = await _cacheService.GetAsync<List<LearningWord>>(cachekey);
            var res = new List<LearningWordViewModelDTO>();
            if (cached.IsNullOrEmpty())
            {
                cached = await _learningRepository.GetLearningWordsWithValues(UserId, token);
                if (!cached.IsNullOrEmpty())
                    cached = cached.OrderBy(lw => lw.CreatedAt).ToList();
                await _cacheService.SetAsync(cachekey, cached);
            }

            res = cached.Select(w => {
                var example = w.Translation.Meanings.FirstOrDefault()?.Examples.FirstOrDefault();
                var exampleText = example?.Sentence ?? string.Empty;
                var exampleTranslation = example?.TranslationValue ?? string.Empty;
                return new LearningWordViewModelDTO(
                    w.Id,
                    w.Translation.SourceWord,
                    w.Translation.WordTranslation,
                    exampleText,
                    exampleTranslation);
            }
              ).ToList();

            var paginated = res?.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList() ?? new List<LearningWordViewModelDTO>();
            var totalPages = (int)Math.Ceiling((double)(res?.Count ?? 0) / pageSize);
            var totalCount = res?.Count ?? 0;
            var response = new LearningWordsResultDTO(totalPages, totalCount, paginated);
            return ServiceResult<LearningWordsResultDTO>.Success(response);
        }

        public async Task<ServiceResult<LearningWordModelDTO>> GetLearningModelAsync(int learningId, CancellationToken token)
        {
            var cachekey = CacheExtensions.BuildCacheLearningWordsKey(UserId);
            var cachedList = await _cacheService.GetAsync<List<LearningWord>>(cachekey);
            LearningWord? entity;
            if (cachedList.IsNullOrEmpty())
            {
                entity = await _learningRepository.GetLearningModelByIdAsync(UserId, learningId, token);
            }
            else {
                entity = cachedList.FirstOrDefault(w => w.Id == learningId);
            }
           if(entity == null)
                return ServiceResult<LearningWordModelDTO>.Failure("Learning word was not found.");

            var responseModel = new LearningWordModelDTO() {
                LearningId = learningId,
                UserId = entity.UserId,
                Source = entity.Translation.SourceWord,
                Meanings = _mapper.Map<List<WordMeaningDTO>>(entity.Translation.Meanings),
                TranslationId = entity.TranslationId
            };
            return ServiceResult<LearningWordModelDTO>.Success(responseModel);
        }

        public async Task<ServiceResult<LearningModeResponseDTO>> GetOrderedLearningModelAsync(CancellationToken token, int index = 0)
        {
            var cachekey = CacheExtensions.BuildCacheLearningWordsKey(UserId);
            var cached = await _cacheService.GetAsync<List<LearningWord>>(cachekey);
            if (cached.IsNullOrEmpty())
            {
                cached = await _learningRepository.GetLearningWordsWithValues(UserId, token);
                if(!cached.IsNullOrEmpty())
                    cached = cached.OrderByDescending(lw => lw.CreatedAt).ToList();
                await _cacheService.SetAsync(cachekey, cached);
            }

            if(cached.IsNullOrEmpty())
                return ServiceResult<LearningModeResponseDTO>.Failure("There are no learning words.");
            var entity = cached.ElementAtOrDefault(index);
            if(entity == null)
                throw new Exception($"Learning word at index {index} was not found in the cache.");

            var model = new LearningModeResponseDTO()
            {
                Count = cached.Count,
                Model = new LearningWordModelDTO()
                {
                    LearningId = entity.Id,
                    Source = entity.Translation.SourceWord,
                    TranslationId = entity.TranslationId,
                    UserId = entity.UserId,
                    Meanings = _mapper.Map<List<WordMeaningDTO>>(entity.Translation?.Meanings.ToList() ?? new List<WordMeaning>())
                }
            };
                
            return ServiceResult<LearningModeResponseDTO>.Success(model);
        }

        public async Task<ServiceResult<bool>> LearnNewWordAsync(string word, CancellationToken token)
        {
            var translation = await _translationRepository.GetAsync(SourceLanguage, TargetLanguage, word, token);
            if (translation == null)
            {
                var translatedValue = await _translationProvider.TranslateWordAsync(word, string.Empty, token);
                var newTranslationEntity = new Translation()
                {
                    SourceLang = SourceLanguage,
                    TargetLang = TargetLanguage,
                    SourceWord = word,
                    CreatedAt = DateTime.UtcNow,
                    WordTranslation = translatedValue,
                    IsLearningDataAvailable = false
                };
                await _translationRepository.AddAsync(newTranslationEntity);
            }
                return await LearnWordAsync(word, token);
        }

        public async Task<ServiceResult<CheckLearningDataGenerationResultDTO>> GetLearningDataGenerationStatus(string correlationValue,
            CancellationToken token)
        {
            try
            {
                var message = await _outboxMessageRepository.GetByCorrelationIdAsync(correlationValue, token);
                var res = new CheckLearningDataGenerationResultDTO() {
                    IsActive = !message.ProcessedAtUtc.HasValue
                };

                return ServiceResult<CheckLearningDataGenerationResultDTO>.Success(res);
            }
            catch (Exception e)
            {
                return ServiceResult<CheckLearningDataGenerationResultDTO>.Failure(e.Message);
            }
            
        }

        public async Task RemoveLearningDataInCacheAsync(int userId)
        {
            var cacheKey = CacheExtensions.BuildCacheLearningWordsKey(userId);
            await _cacheService.RemoveAsync(cacheKey);
        }
    }
}
