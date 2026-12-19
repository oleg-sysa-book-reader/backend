using System.Security.Claims;
using BookReader.API.Models.Requests;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Books;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookReader.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class BookController : BaseAPIController
    {
        private readonly IBookService _bookService;

        public BookController(IBookService bookService)
        {
            _bookService = bookService;
        }

        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken token)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out var userId))
            {
                var failureRes = ServiceResult<bool>.Failure("Unable to use user id");
                return GenerateResponse(failureRes, code: StatusCodes.Status401Unauthorized);
            }
            var res = await _bookService.GetByUserIdAsync(userId, token);
            var statusCode = res.IsSuccess
                ? StatusCodes.Status200OK
                : StatusCodes.Status404NotFound;

            return GenerateResponse(res, statusCode);
        }

        [HttpPost]
        public async Task<IActionResult> Add([FromForm] UploadBookRequest request, CancellationToken token)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
            await using var stream = request.File.OpenReadStream();
            var fileDetails = new UploadBookDetailsDTO(request.File.FileName,
                request.Title,
                request.Author,
                request.File.Length,
                userId);
            var res = await _bookService.UploadAsync(stream, fileDetails, token);
            var statusCode = res.IsSuccess ?
                StatusCodes.Status202Accepted :
                StatusCodes.Status400BadRequest;
            return GenerateResponse(res, statusCode);
        }

        [HttpDelete]
        public async Task<IActionResult> Delete(int bookId, CancellationToken token)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
            var res = await _bookService.DeleteAsync(userId, bookId, token);
            var statusCode = res.IsSuccess ?
                StatusCodes.Status202Accepted :
                StatusCodes.Status400BadRequest;
            return GenerateResponse(res, statusCode);
        }
    }
}
