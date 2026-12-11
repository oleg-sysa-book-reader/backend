namespace BookReader.Core.Models.ConfigurationOptions
{
    public class TranslationProviderSettings
    {
        public required string BaseUrl { get; set; }
        public required string ModelName { get; set; }
        public required string PromptVersion { get; set; }
        public required string SecretKey { get; set; }
    }
}
