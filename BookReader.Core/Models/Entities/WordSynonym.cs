namespace BookReader.Core.Models.Entities
{
    public class WordSynonym
    {
        public int Id { get; set; }
        public int WordMeaningId { get; set; }
        public required string Source { get; set; }
        public required string SynonymTranslation { get; set; }
        public required WordMeaning Meaning { get; set; }
    }
}
