using System.Security.Claims;
using BookReader.API.Models.Responses;
using BookReader.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookReader.API.Controllers
{
    public abstract class BaseAPIController : ControllerBase
    {
        protected IActionResult GenerateResponse<T>(ServiceResult<T> result, int? code = null)
        {
            var response = new ApiResponse<T>()
            {
                Data = result.Data,
                Code = code ?? (result.IsFailure ? StatusCodes.Status400BadRequest : StatusCodes.Status200OK),
                Success = result.IsSuccess, 
                ErrorMessage = result.Error
            };

            return StatusCode(response.Code, response);
        }

        protected int UserId
        {
            get
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdClaim, out var userId))
                    return 0;
                else return userId;
            }
        }
    }
}
