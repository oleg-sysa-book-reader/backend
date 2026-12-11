using BookReader.Core.Models;

namespace BookReader.AILearningProcessor.Abstract
{
    public interface IAiLearningService
    {
        Task<ServiceResult<bool>> BuildLearningData(int learningId,
            string sourceLang,
            string targetLang,
            string? correlationId,
            CancellationToken token);
        Task<ServiceResult<bool>> ImportUserLearningWordsAsync(string blobFileName,
            CancellationToken token);
    }
}
