namespace BookReader.Core.Models.DTO.Translation
{
    public class WordsListTranslationDataDTO
    {
        public Dictionary<string, List<WordMeaningDTO>> Meanings { get; set; } = new Dictionary<string, List<WordMeaningDTO>>();
    }
}
