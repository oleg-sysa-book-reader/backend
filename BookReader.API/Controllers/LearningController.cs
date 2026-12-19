using BookReader.API.Models.Requests;
using BookReader.Core.Abstract.Services.Translations;
using Microsoft.AspNetCore.Mvc;

namespace BookReader.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LearningController : BaseAPIController
    {
        private readonly IApiLearningService _learningService;
        public LearningController(IApiLearningService learningService)
        {
            _learningService = learningService;
        }

        [HttpPost]
        public async Task<IActionResult> AddExistingToLearning([FromBody] string value, CancellationToken token)
        {
            var res = await _learningService.LearnWordAsync(value, token);
            return GenerateResponse(res);
        }

        [HttpPost("AddNewToLearning")]
        public async Task<IActionResult> AddNewToLearning([FromBody] string value, CancellationToken token)
        {
            var res = await _learningService.LearnNewWordAsync(value, token);
            return GenerateResponse(res);
        }

        [HttpDelete("{learningWordId:int}")]
        public async Task<IActionResult> DeleteLearningWord(int learningWordId, CancellationToken token)
        {
            var res = await _learningService.DeleteUserLearningWordAsync(learningWordId, token);
            var code = res.IsSuccess ?
                StatusCodes.Status200OK :
                StatusCodes.Status404NotFound;
            return GenerateResponse(res, code);
        }

        [HttpGet]
        public async Task<IActionResult> GetUserVocabulary([FromQuery] BasePaginationRequest request, CancellationToken token)
        {
            var res = await _learningService.GetUserVocabulary(request.pageSize, request.pageNumber, token);
            return GenerateResponse(res);
        }
        [HttpGet("GetLearningDataGenerationStatus")]
        public async Task<IActionResult> GetLearningDataGenerationStatus(string correlationValue, CancellationToken token)
        {
            var res = await _learningService.GetLearningDataGenerationStatus(correlationValue, token);
            return GenerateResponse(res);
        }

        [HttpPost("import")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportWords([FromForm] IFormFile file, CancellationToken token)
        {
            if (file == null || file.Length == 0)
                return BadRequest("An Excel file is required.");

            if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Only .xlsx files are supported.");

            await using var stream = file.OpenReadStream();
            var res = await _learningService.ImportUserLearningWordsAsync(stream, token);
            return GenerateResponse(res);
        }

        [HttpGet("export")]
        public async Task<IActionResult> ExportWords(CancellationToken token)
        {
            var res = await _learningService.ExportUserLearningWordsAsync(token);
            return File(
                res.Data!.result,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "learning-words.xlsx");
        }

        [HttpGet("learning-word")]
        public async Task<IActionResult> GetLearningModel(int learningId, CancellationToken token)
        {
            var res = await _learningService.GetLearningModelAsync(learningId, token);
            return GenerateResponse(res);
        }

        [HttpGet("learning-mode")]
        public async Task<IActionResult> GetLatestLearningModel(CancellationToken token, int index)
        {
            var res = await _learningService.GetOrderedLearningModelAsync(token, index);
            return GenerateResponse(res);
        }
    }
}
