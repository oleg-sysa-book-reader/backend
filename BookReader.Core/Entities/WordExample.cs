namespace BookReader.Core.Entities
{
    public class WordExample
    {
        public int Id { get; set; }
        public int TranslationId { get; set; }
        public required string Sentence { get; set; }
        public required string TranslationValue { get; set; }
        public required Translation Translation { get; set; }
    }
}
