namespace BookReader.Core.Models.DTO.Learning
{
    public record LearningWordsResultDTO(int totalPages, int totalCount, List<LearningWordViewModelDTO> data);
}
