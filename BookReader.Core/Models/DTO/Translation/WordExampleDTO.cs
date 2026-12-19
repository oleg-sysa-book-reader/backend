namespace BookReader.Core.Models.DTO.Translation
{
    public class WordExampleDTO
    {
        public int Id { get; set; }
        public int WordMeaningId { get; set; }
        public required string Source { get; set; }
        public required string Translation { get; set; }
        
    }
}
