using DeepL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookReader.Infrastructure.Services.Translations.Providers
{
    public class DeeplProvider : ITranslationProvider
    {
        private readonly ILogger<DeeplProvider> _logger;
        private readonly IConfiguration _config;

        public DeeplProvider(ILogger<DeeplProvider> logger, IConfiguration config)
        {
            _logger = logger;
            _config = config;
        }
        public async Task<string> TranslateSentenseAsync(string sentence, CancellationToken token)
        {
            var apikey = _config["ApiKeys:DeplKey"]!;
            var client = new DeepLClient(apikey);

            var translatedText = await client.TranslateTextAsync(
                sentence,
                null,
                LanguageCode.Ukrainian,
                cancellationToken: token);
            return translatedText.Text;
        }

        public async Task<string> TranslateWordAsync(string word, string? context, CancellationToken token)
        {
            var apikey = _config["ApiKeys:DeplKey"]!;
            var client = new DeepLClient(apikey);
            var options = new TextTranslateOptions
            {
                Context = context
            };

            var translatedText = await client.TranslateTextAsync(word,
                null,
                LanguageCode.Ukrainian,
                cancellationToken: token,
                options: options);

            return translatedText.Text;
        }

        //public async Task<Dictionary<string, (string, PartsOfSpeech)>> TranslateBatchAsync(List<string> words, CancellationToken token)
        //{
        //    var apikey = _config["AIIntegration:DeplKey"]!;
        //    var client = new DeepLClient(apikey);
        //    var targetLang = _config["Translation:TargetLang"]!;
        //    var translatedList = await client.TranslateTextAsync(
        //        words,
        //        null,
        //        targetLang, cancellationToken: token);

        //    return words
        //        .Select((input, index) => (input, (translatedList[index].Text, PartsOfSpeech.Unknown)))
        //        .ToDictionary();
        //}
    }
}
