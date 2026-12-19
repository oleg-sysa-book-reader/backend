using BookReader.Core.Abstract.Services.AI;
using BookReader.Core.Models.ConfigurationOptions;
using Microsoft.Extensions.Options;

namespace BookReader.Core.Business
{
    public class TranslationProviderConfiguration : ITranslationProviderConfiguration
    {
        private readonly TranslationOptions _options;

        public TranslationProviderConfiguration(IOptions<TranslationOptions> options)
        {
            _options = options.Value;
        }

        public TranslationProviderSettings GetActiveSettings(string? providerName = null)
        {
            var activeProvider = providerName ?? _options.ActiveProvider;
            if (!_options.Providers.TryGetValue(
                   activeProvider, out var settings))
            {
                throw new InvalidOperationException(
                    $"Provider '{activeProvider}' not found.");
            }

            return settings;
        }
    }
}
