using BookReader.Core.Models.ConfigurationOptions;

namespace BookReader.Core.Abstract.Services.AI
{
    public interface ITranslationProviderConfiguration
    {
        TranslationProviderSettings GetActiveSettings(string? providerName = null);
    }
}
