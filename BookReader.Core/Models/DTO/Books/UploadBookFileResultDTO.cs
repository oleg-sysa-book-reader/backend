using BookReader.Core.Enums;

namespace BookReader.Core.Models.DTO.Books
{
    public sealed record UploadBookFileResultDTO(BookStatus Status, string Path);
}
