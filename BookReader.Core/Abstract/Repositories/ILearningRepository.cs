using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Repositories
{
    public interface ILearningRepository : IRepository
    {
        Task<LearningWord> GetLearningModelByIdAsync(int userId, int id, CancellationToken token);
        Task<int?> GetLatestLearningWordIdAsync(int userId, CancellationToken token);
        Task AddWordsBatchAsync(IReadOnlyCollection<LearningWord> learningWords, CancellationToken token, bool enforceSaving = true);
        Task<bool> DeleteWordAsync(int userId, int learningWordId, CancellationToken token);
        Task<List<LearningWord>> GetLearningWords(int userId, CancellationToken token, int? translationId = null);
        Task<List<LearningWord>> GetLearningWordsWithValues(int userId, CancellationToken token, int? translationId = null);
    }
}
