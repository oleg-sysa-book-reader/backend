namespace BookReader.Core.Models.DTO.Learning
{
    public class LearningModeResponseDTO
    {
        public int Count { get; set; }
        public required LearningWordModelDTO Model { get; set; }
    }
}
