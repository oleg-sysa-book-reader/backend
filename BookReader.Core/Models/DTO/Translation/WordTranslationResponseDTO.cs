namespace BookReader.Core.Models.DTO.Translation
{
    public class WordTranslationResponseDTO
    {
        public List<WordMeaningDTO> Meanings { get; set; } = new List<WordMeaningDTO>();
    }
}
