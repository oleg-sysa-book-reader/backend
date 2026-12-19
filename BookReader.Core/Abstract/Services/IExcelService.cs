using BookReader.Core.Models.DTO.Learning;

namespace BookReader.Core.Abstract.Services;

public interface IExcelService
{
    Stream ExportLearningWords(IReadOnlyCollection<LearningWordModelDTO> words);
    IReadOnlyCollection<string> ReadLearningWords(Stream stream);
}
