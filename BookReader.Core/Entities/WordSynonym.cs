namespace BookReader.Core.Entities
{
    public class WordSynonym
    {
        public int Id { get; set; }
        public int TranslationId { get; set; }
        public required string Source { get; set; }
        public required string SynonymTranslation { get; set; }
    }
}
