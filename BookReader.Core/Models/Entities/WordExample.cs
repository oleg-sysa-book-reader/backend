namespace BookReader.Core.Models.Entities
{
    public class WordExample
    {
        public int Id { get; set; }
        public int WordMeaningId { get; set; }
        public required string Sentence { get; set; }
        public required string TranslationValue { get; set; }
        public required WordMeaning Meaning{ get; set; }
    }
}
