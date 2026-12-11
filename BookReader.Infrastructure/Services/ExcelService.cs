using BookReader.Core.Abstract.Services;
using BookReader.Core.Models.DTO.Learning;
using ClosedXML.Excel;

namespace BookReader.Infrastructure.Services;

public sealed class ExcelService : IExcelService
{
    public IReadOnlyCollection<string> ReadLearningWords(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault();
        if (worksheet == null)
            return Array.Empty<string>();

        var words = worksheet.Column(1)
            .CellsUsed()
            .Select(cell => cell.GetString().Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToList();

        if (words.Count > 0 && string.Equals(words[0], "English word", StringComparison.OrdinalIgnoreCase))
            words.RemoveAt(0);

        return words;
    }

    public Stream ExportLearningWords(IReadOnlyCollection<LearningWordModelDTO> words)
    {
        ArgumentNullException.ThrowIfNull(words);

        var stream = new MemoryStream();
        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Learning words");

            worksheet.Cell(1, 1).Value = "English word";
            worksheet.Cell(1, 2).Value = "Translation";
            worksheet.Cell(1, 3).Value = "English example sentence";
            worksheet.Cell(1, 4).Value = "Example sentence translation";
            worksheet.Cell(1, 5).Value = "Synonyms";
            worksheet.Range(1, 1, 1, 5).Style.Font.Bold = true;

            var row = 2;
            foreach (var word in words)
            {
                foreach (var meaning in word.Meanings)
                {
                    var example = meaning.Examples.FirstOrDefault();
                    var synonyms = string.Join(", ", meaning.Synonyms
                        .Select(synonym => synonym.Source)
                        .Where(synonym => !string.IsNullOrWhiteSpace(synonym)));

                    worksheet.Cell(row, 1).Value = string.Empty;
                    worksheet.Cell(row, 2).Value = meaning.WordTranslation;
                    worksheet.Cell(row, 3).Value = example?.Source ?? string.Empty;
                    worksheet.Cell(row, 4).Value = example?.Translation ?? string.Empty;
                    worksheet.Cell(row, 5).Value = synonyms;
                    row++;
                }
            }

            worksheet.Columns(1, 5).AdjustToContents();
            workbook.SaveAs(stream);
        }

        stream.Position = 0;
        return stream;
    }
}
