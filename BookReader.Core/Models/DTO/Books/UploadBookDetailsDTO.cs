namespace BookReader.Core.Models.DTO.Books
{
    public record UploadBookDetailsDTO(string FileName, string Title, string Author, long FileSize, int UserId);
}
