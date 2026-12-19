using BookReader.Core.Models;
using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Services.Translations
{
    public interface ITranslationService
    {
        Task<ServiceResult<string>> TranslateWordAsync(string input, string sentenceContext, CancellationToken token);
        Task<ServiceResult<List<Translation>>> TranslateBatchAsync(List<string> words, CancellationToken token);
        Task<ServiceResult<string>> TranslateSentenceAsync(string value, CancellationToken token);
    }
}
