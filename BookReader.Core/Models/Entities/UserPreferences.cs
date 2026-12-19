namespace BookReader.Core.Models.Entities
{
    public class UserPreferences
    {
        public int UserId { get; set; }
        public string PrimaryLanguage { get; set; } = null!;
        public string LearningLanguage { get; set; } = null!;
        public User User { get; set; } = null!;
    }
}
