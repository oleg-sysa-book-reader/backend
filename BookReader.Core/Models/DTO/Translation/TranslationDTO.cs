namespace BookReader.Core.Models.DTO.Translation
{
    public class TranslationDTO
    {
        public int Id { get; set; }
        public required string SourceLang { get; set; }
        public required string TargetLang { get; set; }
        public required string SourceWord { get; set; }
        public required string WordTranslation { get; set; }
        public required bool IsLearningDataAvailable { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<WordMeaningDTO> Meanings { get; set; } = [];
    }
}
