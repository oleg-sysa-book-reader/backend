namespace BookReader.Core.Models.DTO.Books
{
    public record UploadBookDetailsDTO(string FileName, long FileSize, int UserId);
}
