namespace BookReader.Core.Models.DTO.Users
{
    public class UserDTO
    {
        public int Id { get; set; }
        public required string Email { get; set; }
        public string? ExternalId { get; set; }
        public int RoleId { get; set; }
    }
}
