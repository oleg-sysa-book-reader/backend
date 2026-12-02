using BookReader.Core.Entities;

namespace BookReader.Core.Abstract.Repositories
{
    public interface IWordSynonymRepository : IRepository
    {
        Task AddAsync(WordSynonym synonym, CancellationToken token);
        Task AddBatchAsync(IReadOnlyCollection<WordSynonym> synonyms, CancellationToken token, bool enforceSaving = true);
        Task<List<WordSynonym>> GetByTranslationIdAsync(int translationId, CancellationToken token);
        Task<bool> DeleteAsync(int id, CancellationToken token);
    }
}
