namespace BookReader.Infrastructure.Services.Translations.Providers
{
    public interface ITranslationProvider
    {
        Task<string> TranslateSentenseAsync(string sentence, CancellationToken token);
        Task<string> TranslateWordAsync(string word, string? context, CancellationToken token);
        //Task<Dictionary<string, (string, PartsOfSpeech)>> TranslateBatchAsync(List<string> words, CancellationToken token);
    }
}
