using BookReader.Core.Abstract.Services;
using BookReader.Core.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookReader.Infrastructure.Services.Translations.Providers
{
    public class OpenAIProvider : IAIBaseProvider
    {

        private readonly ILogger<OpenAIProvider> _logger;
        private readonly IConfiguration _config;
        public string ModelName => _config["ApiKeys:OpenAIModelName"] ??
            throw new InvalidOperationException("OpenAI model name is not configured.");
        public string PromptVersion => _config["ApiKeys:OpenAIPromptVersion"] ??
            throw new InvalidOperationException("OpenAI prompt version is not configured.");
        public OpenAIProvider(IConfiguration config, ILogger<OpenAIProvider> logger)
        {
            _logger = logger;
            _config = config;
        }

        Task<Dictionary<string, (string,PartsOfSpeech)>> ITranslationProvider.TranslateBatchAsync(List<string> words, CancellationToken token)
        {
            throw new NotImplementedException();
        }

        public Task<PartsOfSpeech> DeterminePartOfSpeech(string word, string? context, CancellationToken token)
        {
            throw new NotImplementedException();
        }

        public Task<(string, string)> TranslateSentenseAsync(string sentence, CancellationToken token)
        {
            throw new NotImplementedException();
        }

        public Task<string> TranslateWordAsync(string word, string? context, PartsOfSpeech partOfSpeech, CancellationToken token)
        {
            throw new NotImplementedException();
        }
    }
}
