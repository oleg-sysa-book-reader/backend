using BookReader.Core.Enums;
namespace BookReader.Core.Models.Entities
{
    public class WordMeaning
    {
        public int Id { get; set; }
        public int TranslationId { get; set; }
        public required string WordTranslation { get; set; }
        public PartsOfSpeech PartOfSpeech { get; set; }

        public Translation Translation { get; set; } = null!;
        public ICollection<WordExample> Examples { get; set; } = [];
        public ICollection<WordSynonym> Synonyms { get; set; } = [];
    }
}
