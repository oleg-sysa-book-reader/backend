using BookReader.Core.Models.DTO.Translation;

namespace BookReader.Core.Models.DTO.Learning
{
    public class LearningWordResultDTO
    {
        public List<WordExampleDTO> Examples { get; set; } = [];
        public List<WordSynonymDTO> Synonyms { get; set; } = [];
    }
}
