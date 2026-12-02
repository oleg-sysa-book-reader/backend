using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Business;
using BookReader.Core.DTOs.Models;
using BookReader.Core.Entities;
using BookReader.Core.Enums;
using BookReader.Core.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookReader.Infrastructure.Services.Translations
{
    public class AITranslationService : BaseService<AITranslationService>, ITranslationService
    {
        private readonly ICacheService _cacheService;
        private readonly ITranslationRepository _translationRespository;
        private readonly IAIBaseProvider _translationProvider;
        public AITranslationService(ICacheService cacheService,
            ITranslationRepository translationRespository,
            IConfiguration config,
            ILogger<AITranslationService> logger,
            IAIBaseProvider translationProvider,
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
                if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(sentenceContext))
                    return ServiceResult<string>.Failure("Input or sentence context is null or empty");
                var sourceLang = _config["Translation:SourceLang"] ??
                    throw new InvalidOperationException("Source lang is not configured.");
                var targetLang = _config["Translation:TargetLang"] ??
                    throw new InvalidOperationException("Target lang is not configured.");

                var partOfSpeech = await _translationProvider.DeterminePartOfSpeech(input, sentenceContext, token);
                var translationKey = input.BuildCacheTranslationKey(sourceLang, targetLang, partOfSpeech);
                var cachedTranslation = await _cacheService.GetAsync<string>(translationKey);
                if (!string.IsNullOrEmpty(cachedTranslation))
                    return ServiceResult<string>.Success(cachedTranslation);

                var translationEntity = await _translationRespository.GetAsync(sourceLang, targetLang, input, token);
                if (translationEntity == null)
                {
                    var res = await _translationProvider.TranslateWordAsync(input, sentenceContext, partOfSpeech, token);
                    translationEntity = new Translation()
                    {
                        SourceLang = sourceLang,
                        TargetLang = targetLang,
                        SourceWord = input,
                        TranslatedWord = res,
                        AIModel = _translationProvider.ModelName,
                        CreatedAt = DateTime.UtcNow,
                        PartOfSpeech = partOfSpeech,
                        PromptVersion = _translationProvider.PromptVersion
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
            if (words.IsNullOrEmpty())
                return ServiceResult<List<Translation>>.Failure("Words list is null or empty");

            var sourceLang = _config["Translation:SourceLang"]!;
            var targetLang = _config["Translation:TargetLang"]!;
            var translationsList = await _translationProvider.TranslateBatchAsync(words, token);
            var toAddList = new List<Translation>();
            foreach (var word in words)
            {
                if (!translationsList.TryGetValue(word, out var translation))
                    continue;
                var translationEntry = new Translation()
                {
                    SourceLang = sourceLang,
                    TargetLang = targetLang,
                    SourceWord = word,
                    TranslatedWord = translation.Item1,
                    CreatedAt = DateTime.UtcNow,
                    AIModel = _translationProvider.ModelName,
                    PartOfSpeech = translation.Item2,
                    PromptVersion = _translationProvider.PromptVersion
                };
               
                toAddList.Add(translationEntry);
                var translationKey = word.BuildCacheTranslationKey(sourceLang, targetLang, PartsOfSpeech.Unknown);
                await _cacheService.SetAsync<string>(translationKey, translationEntry.TranslatedWord);
            }
            if(!toAddList.IsNullOrEmpty())
                await _translationRespository.AddTranslationBatchAsync(toAddList, token);

            return ServiceResult<List<Translation>>.Success(toAddList);
        }

        public async Task<ServiceResult<string>> TranslateSentenceAsync(string value, CancellationToken token)
        {
            var res = await _translationProvider.TranslateSentenseAsync(value, token);
            return ServiceResult<string>.Success(res.Item2);
        }
    }
}
