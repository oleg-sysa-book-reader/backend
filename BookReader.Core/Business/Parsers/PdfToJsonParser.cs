using System.Text.RegularExpressions;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Enums;
using BookReader.Core.Models.DTO.Books;
using UglyToad.PdfPig;

namespace BookReader.Core.Business.Parsers
{
    public class PdfToJsonParser : IParser
    {
        public BookExtension Extension => BookExtension.pdf;
        private readonly IStorageService _storageService;

        public PdfToJsonParser(IStorageService storageService)
        {
            _storageService = storageService;
        }

        public async Task<CompositeNodeDTO> ParseFile(string path)
        {
            var chapters = new List<CompositeNodeDTO>();

            using var stream = await _storageService.GetBookAsync(path);
            using var document = PdfDocument.Open(stream);
            foreach (var (page, index) in document.GetPages()
                         .Select((page, index) => (page, index)))
            {
                var chapter = new CompositeNodeDTO
                {
                    NodeType = TextNodeType.Chapter
                };

                chapter.Attributes.Add(
                    "data-chapter-id",
                    index.ToString());

                chapters.Add(chapter);

                var text = page.Text;

                if (string.IsNullOrWhiteSpace(text))
                    continue;

                var paragraphs = SplitIntoParagraphs(text);

                for (int i = 0; i < paragraphs.Count; i++)
                {
                    var paragraphText = paragraphs[i];

                    var paragraph = new CompositeNodeDTO
                    {
                        NodeType = TextNodeType.Paragraph
                    };

                    paragraph.Attributes.Add(
                        "data-paragraph-id",
                        i.ToString());

                    chapter.Children.Add(paragraph);

                    var sentences = Regex.Matches(
                            paragraphText,
                            @"[^.!?]+(?:[.!?]+|$)")
                        .Select(x => x.Value.Trim())
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .ToList();

                    //paragraph.CharsCount =
                    //    sentences.Sum(x => x.Length);

                    for (int j = 0; j < sentences.Count; j++)
                    {
                        var sentenceText = sentences[j];

                        var sentence = new CompositeNodeDTO
                        {
                            NodeType = TextNodeType.Sentence,
                            //CharsCount = sentenceText.Length
                        };

                        sentence.Attributes.Add(
                            "data-sentence-id",
                            j.ToString());

                        paragraph.Children.Add(sentence);

                        var words = sentenceText
                            .Split(
                                [' ', ','],
                                StringSplitOptions.RemoveEmptyEntries);

                        for (int k = 0; k < words.Length; k++)
                        {
                            var wordText = words[k];
                           
                            var lastChar = wordText.Last();
                            var hasEndSign = !char.IsWhiteSpace(lastChar) && char.IsPunctuation(lastChar);
                            
                            var word = new TextNodeDTO
                            {
                                Value = hasEndSign ? wordText[..^1] : wordText,
                                NodeType = TextNodeType.Word
                            };

                            word.Attributes.Add(
                                "data-word-id",
                                k.ToString());

                            sentence.Children.Add(word);
                            if (hasEndSign)
                            {
                                var lastSymbol = new TextNodeDTO
                                {
                                    Value = lastChar.ToString(),
                                    NodeType = TextNodeType.Sign
                                };

                                lastSymbol.Attributes.Add(
                                    "data-sign-id",
                                    (++k).ToString());

                                sentence.Children.Add(lastSymbol);
                            }
                        }
                    }
                }

                //chapter.CharsCount =
                //    chapter.Children.Sum(x => x.CharsCount);
            }
            var bookNode = new CompositeNodeDTO()
            {
                NodeType = TextNodeType.Document,
                // CharsCount = chapters.Sum(c => c.CharsCount),
            };

            bookNode.Children.AddRange(chapters);
            return bookNode;
        }

        private static List<string> SplitIntoParagraphs(string text)
        {
            return Regex
                .Split(text, @"\r?\n\s*\r?\n")
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();
        }
    }
}
