using BookReader.Core.Abstract.Business;
using BookReader.Core.Enums;

namespace BookReader.Core.Models.DTO.Books
{
    public class CompositeNodeDTO : ITextElement
    {
        public List<ITextElement> Children { get; set; } = new();
        public required TextNodeType NodeType { get; init; }
        public Dictionary<string, string> Attributes { get; set; } = new();
        public int CharsCount => Children.Sum(c => c.CharsCount);

        public string GetText()
        {
            return string.Concat(Children.Select(c => c.GetText()));
        }
    }

    public class TextNodeDTO : ITextElement
    {
        public required TextNodeType NodeType { get; init; }
        public required string Value { get; init; }
        public Dictionary<string, string> Attributes { get; set; } = new();
        public int CharsCount => Value.Length;
        public string GetText() => Value;
    }
}
