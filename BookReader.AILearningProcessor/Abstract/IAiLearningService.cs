using BookReader.Core.Models;

namespace BookReader.AILearningProcessor.Abstract
{
    public interface IAiLearningService
    {
        Task<ServiceResult<bool>> BuildLearningData(int learningId,
            string sourceLang,
            string targetLang,
            int userId,
            string? correlationId,
            CancellationToken token);

        Task<ServiceResult<bool>> ImportUserLearningWordsAsync(int userId,
            string blobFileName,
            string? correlationId,
            CancellationToken token);
    }
}
