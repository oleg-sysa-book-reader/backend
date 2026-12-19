using BookReader.Core.Enums;
using BookReader.Core.Models.DTO.Books;

namespace BookReader.Core.Abstract.Services
{
    public interface IParser
    {
        BookExtension Extension { get; }
        //Task<Dictionary<int, string>> ParseFile(string path);
        Task<CompositeNodeDTO> ParseFile(string path);
    }
}
