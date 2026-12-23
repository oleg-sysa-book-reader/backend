using BookReader.Core.Abstract.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookReader.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : BaseAPIController
    {
        private readonly IUserService _userService;
        public UserController(IUserService userService)
        {
            _userService = userService;
        }
        [HttpGet("GetUserInfo")]
        public async Task<IActionResult> GetUserInfo(CancellationToken token)
        {
            var res = await _userService.GetUserInfo(token);
            return GenerateResponse(res);
        }
    }
}
