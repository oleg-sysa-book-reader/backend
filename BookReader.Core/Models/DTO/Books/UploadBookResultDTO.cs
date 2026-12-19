using BookReader.Core.Enums;
using BookReader.Core.Models.Entities;

namespace BookReader.Core.Models.DTO.Books
{
    public sealed record UploadBookResultDTO(Book? Book, BookStatus Status);
}
