using BookReader.Core.Enums;

namespace BookReader.Core.Abstract.Services
{
    public interface ITranslationProvider
    {
        Task<string> TranslateWordAsync(string word, string? context, PartsOfSpeech partOfSpeech, CancellationToken token);
        Task<(string, string)> TranslateSentenseAsync(string sentence, CancellationToken token);
        Task<Dictionary<string, (string, PartsOfSpeech)>> TranslateBatchAsync(List<string> words, CancellationToken token);
        Task<PartsOfSpeech> DeterminePartOfSpeech(string word, string? context, CancellationToken token);
    }
}
