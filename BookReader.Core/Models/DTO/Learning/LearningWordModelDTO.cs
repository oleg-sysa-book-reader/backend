using BookReader.Core.Models.DTO.Translation;

namespace BookReader.Core.Models.DTO.Learning
{
    public class LearningWordModelDTO
    {
        public int LearningId { get; set; }
        public int TranslationId { get; set; }
        public int UserId { get; set; }
        public required string Source { get; set; }
        public List<WordMeaningDTO> Meanings { get; set; } = new List<WordMeaningDTO>();
    }
}
