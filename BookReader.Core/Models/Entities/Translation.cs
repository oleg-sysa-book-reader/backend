namespace BookReader.Core.Models.Entities
{
    public class Translation
    {
        public int Id { get; set; }
        public required string SourceLang { get; set; }
        public required string TargetLang { get; set; }
        public required string SourceWord { get; set; }
        public required string WordTranslation { get; set; }
        public required bool IsLearningDataAvailable{ get; set; }
        public DateTime CreatedAt { get; set; }

        public ICollection<WordMeaning> Meanings { get; set; } = [];

    }
}
