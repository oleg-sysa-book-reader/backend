using System.Security.Claims;
using BookReader.Core.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookReader.Core.Business
{
    public abstract class BaseService<T>
    {
        protected readonly IHttpContextAccessor _httpContextAccessor;
        protected readonly IConfiguration _config;
        protected readonly ILogger<T> _logger;
        public BaseService(IConfiguration config, ILogger<T> logger, IHttpContextAccessor accessor)
        {
            _config = config;
            _logger = logger;
            _httpContextAccessor = accessor;
        }

        /// <summary>
        /// Only for http services (not consumers)
        /// </summary>
        protected string? CorrelationId =>
            _httpContextAccessor.HttpContext?
                .Request.Headers["X-Correlation-ID"]
                .FirstOrDefault();

        protected int UserId
        {
            get
            {
                var raw = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(raw))
                    throw new Exception("UserId is null");
                if (!int.TryParse(raw, out var id))
                    throw new Exception("UserId is not a valid integer");
                return id;
            }
        }

        protected string SourceLanguage
        {
            get
            {
                var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(GeneralConstants.SOURCE_LANG);
                if (string.IsNullOrEmpty(value))
                    throw new Exception("Source Language value is null");
               
                return value;
            }
        }

        protected string TargetLanguage
        {
            get
            {
                var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(GeneralConstants.TARGET_LANG);
                if (string.IsNullOrEmpty(value))
                    throw new Exception("Target Language value is null");

                return value;
            }
        }




    }
}
