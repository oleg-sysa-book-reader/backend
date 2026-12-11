using BookReader.Core.Enums;

namespace BookReader.Core.Models.DTO.Books
{
    public sealed record UploadFileResultDTO(BookStatus Status, string Path);
}
