using BookReader.Core.Enums;

namespace BookReader.Core.Entities
{
    public class Translation
    {
        public int Id { get; set; }
        public required string SourceLang { get; set; }
        public required string TargetLang { get; set; }
        public required string SourceWord { get; set; }
        public required string TranslatedWord { get; set; }
        public required PartsOfSpeech PartOfSpeech { get; set; }
        public string AIModel { get; set; } = null!;
        public string PromptVersion { get; set; } = null!;
        public DateTime CreatedAt { get; set; }

        public ICollection<WordExample> Examples { get; set; } = [];
        public ICollection<WordSynonym> Synonyms { get; set; } = [];

    }
}
