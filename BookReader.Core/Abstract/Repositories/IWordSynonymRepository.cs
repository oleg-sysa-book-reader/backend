using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Repositories
{
    public interface IWordSynonymRepository : IRepository
    {
        Task AddAsync(WordSynonym synonym, CancellationToken token);
        Task AddBatchAsync(List<WordSynonym> synonyms, CancellationToken token, bool enforceSaving = true);
        Task<List<WordSynonym>> GetByMeaningIdAsync(int meaningId, CancellationToken token);
        Task<bool> DeleteAsync(int id, CancellationToken token);
    }
}
