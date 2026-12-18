namespace BookReader.Core.Models.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string Email { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string? PasswordHash { get; set; }
        public string? ExternalId { get; set; }
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;
        public UserPreferences? Preferences { get; set; }
    }
}
