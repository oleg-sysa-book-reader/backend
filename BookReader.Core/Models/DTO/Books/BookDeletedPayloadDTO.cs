namespace BookReader.Core.Models.DTO.Books
{
    public record BookDeletedPayloadDTO(int UserId, int BookId, string OriginalFileName);
}
