using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Repositories
{
    public interface IWordMeaningRepository : IRepository
    {
        Task AddBatchAsync(List<WordMeaning> meanings, CancellationToken token, bool enforceSaving = true);
        Task<List<WordMeaning>> GetByTranslationIdAsync(int translationId, CancellationToken token);
    }
}
