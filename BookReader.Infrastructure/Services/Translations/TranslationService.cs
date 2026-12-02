using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Business;
using BookReader.Core.DTOs.Models;
using BookReader.Core.Extensions;
using BookReader.Core.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using BookReader.Core.Enums;

namespace BookReader.Infrastructure.Services.Translations
{
    public class TranslationService : BaseService<TranslationService>, ITranslationService
    {
        private readonly ICacheService _cacheService;
        private readonly ITranslationRepository _translationRespository;
        private readonly ITranslationProvider _translationProvider;
        public TranslationService(ICacheService cacheService,
            ITranslationRepository translationRespository,
            ITranslationProvider translationProvider,
            IConfiguration config,
            ILogger<TranslationService> logger,
            IHttpContextAccessor httpContextAccessor) : base(config, logger, httpContextAccessor)
        {
            _cacheService = cacheService;
            _translationRespository = translationRespository;
            _translationProvider = translationProvider;
        }
        public async Task<ServiceResult<string>> TranslateAsync(string input, string sentenceContext, CancellationToken token)
        {
            try
            {
                var sourceLang = _config["Translation:SourceLang"]!;
                var targetLang = _config["Translation:TargetLang"]!;
                var translationKey = input.BuildCacheTranslationKey(sourceLang, targetLang, PartsOfSpeech.Unknown);
                var cachedTranslation = await _cacheService.GetAsync<string>(translationKey);
                if (!string.IsNullOrEmpty(cachedTranslation))
                    return ServiceResult<string>.Success(cachedTranslation);

                var translationEntity = await _translationRespository.GetAsync(sourceLang, targetLang, input, token);
                if (translationEntity == null)
                {
                    var res = await _translationProvider.TranslateWordAsync(input, string.Empty, PartsOfSpeech.Unknown, token);
                    translationEntity = new Translation()
                    {
                        SourceLang = sourceLang,
                        TargetLang = targetLang,
                        SourceWord = input,
                        TranslatedWord = res,
                        PartOfSpeech = PartsOfSpeech.Unknown,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _translationRespository.AddTranslationAsync(translationEntity, token);
                }

                await _cacheService.SetAsync<string>(translationKey, translationEntity.TranslatedWord);
                return ServiceResult<string>.Success(translationEntity.TranslatedWord);
            }
            catch (Exception e)
            {
                _logger.LogError("Cannot translate input string. Error: {message}", e.Message);
                return ServiceResult<string>.Failure(e.Message);
            }
        }

        public async Task<ServiceResult<List<Translation>>> TranslateBatchAsync(List<string> words, CancellationToken token)
        {
            try
            {
                var sourceLang = _config["Translation:SourceLang"]!;
                var targetLang = _config["Translation:TargetLang"]!;
                var translationsList = await _translationProvider.TranslateBatchAsync(words, token);
                var newTranslations = new List<Translation>();
                foreach (var translationPair in translationsList)
                {
                    var translationEntity = new Translation()
                    {
                        SourceLang = sourceLang,
                        TargetLang = targetLang,
                        SourceWord = translationPair.Key,
                        TranslatedWord = translationPair.Value.Item1,
                        PartOfSpeech = translationPair.Value.Item2,
                        CreatedAt = DateTime.UtcNow
                    };
                    newTranslations.Add(translationEntity);
                    var translationKey = translationEntity.SourceWord.BuildCacheTranslationKey(sourceLang, targetLang, translationEntity.PartOfSpeech);
                    await _cacheService.SetAsync<string>(translationKey, translationEntity.TranslatedWord);
                }
                if (!newTranslations.IsNullOrEmpty())
                {
                    await _translationRespository.AddTranslationBatchAsync(newTranslations, token);
                }

                return ServiceResult<List<Translation>>.Success(newTranslations);
            }
            catch (Exception e)
            {
                _logger.LogError("Cannot translate input string. Error: {message}", e.Message);
                return ServiceResult<List<Translation>>.Failure(e.Message);
            }
        }

        public async Task<ServiceResult<string>> TranslateSentenceAsync(string value, CancellationToken token)
        {
            try
            {
                var result = await _translationProvider.TranslateSentenseAsync(value, token);
                return ServiceResult<string>.Success(result.Item2);
            }
            catch (Exception e)
            {
                _logger.LogError("Cannot translate input string. Error: {message}", e.Message);
                return ServiceResult<string>.Failure(e.Message);
            }
        }
    }
}
