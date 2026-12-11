using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Learning;

namespace BookReader.Core.Abstract.Services.Translations
{
    public interface IApiLearningService
    {
        Task<ServiceResult<bool>> DeleteUserLearningWordAsync(int learningWordId, CancellationToken token);
        Task<ServiceResult<LearningWordsResultDTO>> GetUserVocabulary(int pageSize, int pageNumber, CancellationToken token);
        Task<ServiceResult<LearningWordsExportResultDTO>> ExportUserLearningWordsAsync(CancellationToken token);
        Task<ServiceResult<bool>> ImportUserLearningWordsAsync(Stream fileStream, CancellationToken token);
        Task<ServiceResult<bool>> LearnWordAsync(string word, CancellationToken token);
    
    }
}
