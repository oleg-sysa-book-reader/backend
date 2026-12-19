using BookReader.Core.Models;
using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Services
{
    public interface IAuthService
    {
        string GenerateToken(User user);
        Task<ServiceResult<string>> RegisterAsync(
            string email,
            string pass,
            string name,
            string primaryLanguage,
            string learningLanguage,
            CancellationToken token);
        Task<ServiceResult<string>> RegisterExternalAsync(
            string email,
            string externalId,
            string name,
            string primaryLanguage,
            string learningLanguage,
            CancellationToken token);
        Task<ServiceResult<string>> LoginAsync(string email, string userIdentifier, CancellationToken token);
        Task<ServiceResult<string>> LoginExternalAsync(string email, string userIdentifier, CancellationToken token);
    }
}
