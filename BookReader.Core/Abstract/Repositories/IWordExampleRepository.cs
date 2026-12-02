using BookReader.Core.Entities;

namespace BookReader.Core.Abstract.Repositories
{
    public interface IWordExampleRepository : IRepository
    {
        Task AddAsync(WordExample example, CancellationToken token);
        Task AddBatchAsync(IReadOnlyCollection<WordExample> examples, CancellationToken token, bool enforceSaving = true);
        Task<List<WordExample>> GetByTranslationIdAsync(int translationId, CancellationToken token);
        Task<bool> DeleteAsync(int id, CancellationToken token);
    }
}
