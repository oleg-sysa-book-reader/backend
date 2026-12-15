using AutoMapper;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Enums;
using BookReader.Core.Events;
using BookReader.Core.Extensions;
using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Learning;
using BookReader.Core.Models.DTO.Translation;
using BookReader.Core.Models.Entities;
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

        public ApiLearningService(ICacheService cacheService,
            ILearningRepository learningRepository,
            IExcelService excelService,
            IConfiguration config,
            ILogger<ApiLearningService> logger,
            IEventPublisher eventPublisher,
            IHttpContextAccessor httpContextAccessor,
            ITranslationRepository translationRepository,
            IStorageService storageService,
            IMapper mapper) : base(config, logger, httpContextAccessor)
        {
            _cacheService = cacheService;
            _learningRepository = learningRepository;
            _excelService = excelService;
            _eventPublisher = eventPublisher;
            _mapper = mapper;
            _translationRepository = translationRepository;
            _storageService = storageService;
        }

        public async Task<ServiceResult<LearningWordsExportResultDTO>> ExportUserLearningWordsAsync(CancellationToken token)
        {
            var words = await _learningRepository.GetLearningWordsWithValues(UserId, token);
            var exportData = words.Select(w=> {

                return new LearningWordModelDTO
                {
                    Id = w.Id,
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
                //var fullPath = Path.Combine(storageImportWordsPath, fileName);
                await _eventPublisher.PublishAsync("import-learning-words", new AiImportWordsEvent(UserId, fileName),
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

        public async Task<ServiceResult<LearningWordsResultDTO>> GetUserVocabulary(int pageSize,
            int pageNumber,
            CancellationToken token)
        {
            var cachekey = CacheExtensions.BuildCacheLearningWordsKey(UserId);
            var data = await _cacheService.GetAsync<List<LearningWordViewModelDTO>>(cachekey);
            if (data.IsNullOrEmpty())
            {
                var dbData = await _learningRepository.GetLearningWordsWithValues(UserId, token);
                data = dbData.Select(w => {
                    var example = w.Translation.Meanings.FirstOrDefault()?.Examples.FirstOrDefault();
                    var exampleText = example?.Sentence ?? string.Empty;
                    var exampleTranslation = example?.TranslationValue ?? string.Empty;
                    return new LearningWordViewModelDTO(w.Translation.SourceWord, w.Translation.WordTranslation, exampleText, exampleTranslation);
                }
               ).ToList();
                await _cacheService.SetAsync(cachekey, data);
            }

            var paginated = data?.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList() ?? new List<LearningWordViewModelDTO>();
            var totalPages = (int)Math.Ceiling((double)(data?.Count ?? 0) / pageSize);
            var totalCount = data?.Count ?? 0;
            var response = new LearningWordsResultDTO(totalPages, totalCount, paginated);
            return ServiceResult<LearningWordsResultDTO>.Success(response);
        }

        public async Task<ServiceResult<bool>> LearnWordAsync(string word, CancellationToken token)
        {
            var translation = await _translationRepository.GetAsync(SourceLanguage, TargetLanguage, word, token);
            if(translation == null)
                throw new Exception($"Translation for word '{word}' not found in the database.");

            var newLearningModel = new LearningWord
            {
                UserId = UserId,
                TranslationId = translation.Id
            };
            await _learningRepository.AddAsync(newLearningModel, token);
            if (!translation.IsLearningDataAvailable)
            {
                await _eventPublisher.PublishAsync("ai-learning-processing",
                    new AiLearningWordEvent(newLearningModel.Id, SourceLanguage, TargetLanguage),
                    CorrelationId,
                    token);
            }
            return ServiceResult<bool>.Success(true);
        }
    }
}
