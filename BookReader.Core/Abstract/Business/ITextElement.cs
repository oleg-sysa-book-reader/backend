using System.Text.Json.Serialization;
using BookReader.Core.Enums;
using BookReader.Core.Models.DTO.Books;

namespace BookReader.Core.Abstract.Business
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(TextNodeDTO), "text")]
    [JsonDerivedType(typeof(CompositeNodeDTO), "composite")]
    public interface ITextElement
    {
        TextNodeType NodeType { get; }
        int CharsCount { get; }
        Dictionary<string, string> Attributes { get; set; }
        string GetText();

    }
}
