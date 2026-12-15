using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Business;
using BookReader.Core.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Models;
using BookReader.Core.Models.Entities;
using BookReader.Core.Abstract.Services.AI;
using BookReader.Infrastructure.Services.Translations.Providers;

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
        public async Task<ServiceResult<string>> TranslateWordAsync(string input, string sentenceContext, CancellationToken token)
        {
            try
            {
                var sourceLang = _config["Translation:SourceLang"]!;
                var targetLang = _config["Translation:TargetLang"]!;
                var translationKey = input.BuildCacheTranslationKey(sourceLang, targetLang);
                var cachedTranslation = await _cacheService.GetAsync<string>(translationKey);
                if (!string.IsNullOrEmpty(cachedTranslation))
                    return ServiceResult<string>.Success(cachedTranslation);

                var translationEntity = await _translationRespository.GetAsync(sourceLang, targetLang, input, token);
                if (translationEntity == null)
                {
                    var translatedValue = await _translationProvider.TranslateWordAsync(input, sentenceContext, token);
                    translationEntity = new Translation()
                    {
                        SourceLang = sourceLang,
                        TargetLang = targetLang,
                        SourceWord = input,
                        CreatedAt = DateTime.UtcNow,
                        WordTranslation = translatedValue,
                        IsLearningDataAvailable = false
                    };
                    await _translationRespository.AddTranslationAsync(translationEntity, token);
                }

                await _cacheService.SetAsync<string>(translationKey, translationEntity.WordTranslation);
                return ServiceResult<string>.Success(translationEntity.WordTranslation);
            }
            catch (Exception e)
            {
                _logger.LogError("Cannot translate input string. Error: {message}", e.Message);
                return ServiceResult<string>.Failure(e.Message);
            }
        }

        public async Task<ServiceResult<List<Translation>>> TranslateBatchAsync(List<string> words, CancellationToken token)
        {
            //need to send event to AI learning service to learn new words
            return ServiceResult<List<Translation>>.Failure("Code implementation in progress");
            //try
            //{
            //    var sourceLang = _config["Translation:SourceLang"]!;
            //    var targetLang = _config["Translation:TargetLang"]!;
            //    var translationsList = new Dictionary<string, Translation>(); //await _translationProvider.GenerateAsync(words, token);
            //    var newTranslations = new List<Translation>();
            //    foreach (var translationPair in translationsList)
            //    {
            //        var translationEntity = new Translation()
            //        {
            //            SourceLang = sourceLang,
            //            TargetLang = targetLang,
            //            SourceWord = translationPair.Key,
            //            CreatedAt = DateTime.UtcNow
            //        };
            //        newTranslations.Add(translationEntity);
            //        var translationKey = translationEntity.SourceWord.BuildCacheTranslationKey(sourceLang, targetLang);
            //        //await _cacheService.SetAsync<string>(translationKey, translationPair.Value.Item1);
            //    }
            //    if (!newTranslations.IsNullOrEmpty())
            //    {
            //        await _translationRespository.AddTranslationBatchAsync(newTranslations, token);
            //    }

            //    return ServiceResult<List<Translation>>.Success(newTranslations);
            //}
            //catch (Exception e)
            //{
            //    _logger.LogError("Cannot translate input string. Error: {message}", e.Message);
            //    return ServiceResult<List<Translation>>.Failure(e.Message);
            //}
        }

        public async Task<ServiceResult<string>> TranslateSentenceAsync(string value, CancellationToken token)
        {
            try
            {
                var result = await _translationProvider.TranslateSentenseAsync(value, token);
                return ServiceResult<string>.Success(result);
            }
            catch (Exception e)
            {
                _logger.LogError("Cannot translate input string. Error: {message}", e.Message);
                return ServiceResult<string>.Failure(e.Message);
            }
        }
    }
}
