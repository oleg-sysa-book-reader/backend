using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Learning;

namespace BookReader.Core.Abstract.Services.Translations
{
    public interface IApiLearningService
    {
        Task<ServiceResult<bool>> DeleteUserLearningWordAsync(int learningWordId, CancellationToken token);
        Task<ServiceResult<LearningWordsResultDTO>> GetUserVocabulary(int pageSize, int pageNumber, CancellationToken token);
        Task<ServiceResult<CheckLearningDataGenerationResultDTO>> GetLearningDataGenerationStatus(string correlationValue, CancellationToken token);
        Task<ServiceResult<LearningWordsExportResultDTO>> ExportUserLearningWordsAsync(CancellationToken token);
        Task<ServiceResult<bool>> ImportUserLearningWordsAsync(Stream fileStream, CancellationToken token);
        Task<ServiceResult<bool>> LearnWordAsync(string word, CancellationToken token);
        Task<ServiceResult<bool>> LearnNewWordAsync(string word, CancellationToken token);
        Task<ServiceResult<LearningWordModelDTO>> GetLearningModelAsync(int learningId, CancellationToken token);
        Task<ServiceResult<LearningModeResponseDTO>> GetOrderedLearningModelAsync(CancellationToken token, int index = 0);
        Task RemoveLearningDataInCacheAsync(int userId);
    
    }
}
