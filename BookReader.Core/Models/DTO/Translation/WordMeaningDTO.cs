using BookReader.Core.Enums;

namespace BookReader.Core.Models.DTO.Translation
{
    public class WordMeaningDTO
    {
        public int Id { get; set; }
        public int TranslationId { get; set; }
        public required string WordTranslation { get; set; }
        public PartsOfSpeech PartOfSpeech { get; set; }
        public List<WordExampleDTO> Examples { get; set; } = [];
        public List<WordSynonymDTO> Synonyms { get; set; } = [];
    }
}
