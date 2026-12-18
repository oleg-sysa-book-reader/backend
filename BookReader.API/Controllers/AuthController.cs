using System.Security.Claims;
using BookReader.API.Extensions;
using BookReader.API.Models.Requests;
using BookReader.Core.Abstract.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;

namespace BookReader.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : BaseAPIController
    {
        private readonly IAuthService _authService;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _environment;
        public AuthController(IWebHostEnvironment environment,
            IConfiguration config,
            IAuthService authService)
        {
            _authService = authService;
            _config = config;
            _environment = environment;
        }


        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request, CancellationToken token)
        {
            var tokenResult = await _authService.RegisterAsync(
                request.Email,
                request.Password,
                request.Name,
                request.PrimaryLanguage,
                request.LearningLanguage,
                token);
            if (tokenResult.IsSuccess)
            {
                Response.SetTokenCookie(_environment, tokenResult.Data!);
                //tokenResult.Data = "success";
            }

            var statusCode = tokenResult.IsSuccess ?
                StatusCodes.Status201Created :
                StatusCodes.Status409Conflict;
            return GenerateResponse(tokenResult, statusCode);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request, CancellationToken token)
        {
            var tokenResult = await _authService.LoginAsync(request.Email, request.Password, token);
            if (tokenResult.IsSuccess)
            {
                Response.SetTokenCookie(_environment, tokenResult.Data!);
            }
            var statusCode = tokenResult.IsSuccess ?
                StatusCodes.Status200OK :
                StatusCodes.Status401Unauthorized;
            return GenerateResponse(tokenResult, statusCode);
        }

        [HttpPost("logout")]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("access_token", new CookieOptions
            {
                Path = "/",
                Secure = true,
                SameSite = SameSiteMode.None
            });
            return Ok();
        }

        [HttpGet("google")]
        public IActionResult GoogleLogin(
            string mode,
            string? name,
            string? primaryLanguage,
            string? learningLanguage)
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = $"/api/auth/google-callback-{mode}"
            };

            if (mode == "register")
            {
                if (string.IsNullOrWhiteSpace(name)
                    || string.IsNullOrWhiteSpace(primaryLanguage)
                    || string.IsNullOrWhiteSpace(learningLanguage))
                {
                    return BadRequest("Registration profile is required");
                }

                properties.Items["name"] = name;
                properties.Items["primaryLanguage"] = primaryLanguage;
                properties.Items["learningLanguage"] = learningLanguage;
            }

            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        [HttpGet("google-callback-login")]
        public async Task<IActionResult> GoogleCallbackLogin(CancellationToken token)
        {
            var result = await HttpContext.AuthenticateAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            if (!result.Succeeded)
                return Unauthorized();

            var email = result.Principal.FindFirst(ClaimTypes.Email)?.Value;
            var externalId = result.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(externalId))
                return Unauthorized();

            var res = await _authService.LoginExternalAsync(email, externalId, token);
            if (res.IsSuccess)
            {
                Response.SetTokenCookie(_environment, res.Data!);
            }
            var appUrl = _config["App:BaseUrl"];
            return Redirect($"{appUrl}/dashboard");
        }

        [HttpGet("google-callback-register")]
        public async Task<IActionResult> GoogleCallbackRegister(CancellationToken token)
        {
            var result = await HttpContext.AuthenticateAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            if (!result.Succeeded)
                return Unauthorized();

            var email = result.Principal.FindFirst(ClaimTypes.Email)?.Value;
            var externalId = result.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(externalId))
                return Unauthorized();

            var name = result.Properties?.Items["name"];
            var primaryLanguage = result.Properties?.Items["primaryLanguage"];
            var learningLanguage = result.Properties?.Items["learningLanguage"];
            if (string.IsNullOrWhiteSpace(name)
                || string.IsNullOrWhiteSpace(primaryLanguage)
                || string.IsNullOrWhiteSpace(learningLanguage))
            {
                return BadRequest("Registration profile is required");
            }

            var res = await _authService.RegisterExternalAsync(
                email,
                externalId,
                name,
                primaryLanguage,
                learningLanguage,
                token);
            if (res.IsSuccess)
            {
                Response.SetTokenCookie(_environment, res.Data!);
            }
            var appUrl = _config["App:BaseUrl"];
            return Redirect($"{appUrl}/dashboard");
        }
    }
}
