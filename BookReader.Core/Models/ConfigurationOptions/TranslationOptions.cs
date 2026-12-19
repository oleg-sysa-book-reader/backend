namespace BookReader.Core.Models.ConfigurationOptions
{
    public class TranslationOptions
    {
        public required string ActiveProvider { get; set; }
        public Dictionary<string, TranslationProviderSettings> Providers { get; set; } = new();
    }
}
