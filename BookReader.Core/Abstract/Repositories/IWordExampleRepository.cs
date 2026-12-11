using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Repositories
{
    public interface IWordExampleRepository : IRepository
    {
        Task AddAsync(WordExample example, CancellationToken token);
        Task AddBatchAsync(List<WordExample> examples, CancellationToken token, bool enforceSaving = true);
        Task<List<WordExample>> GetByMeaningIdAsync(int translationId, CancellationToken token);
        Task<bool> DeleteAsync(int id, CancellationToken token);
    }
}
