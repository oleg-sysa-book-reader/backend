using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Constants;
using BookReader.Core.Models;
using BookReader.Core.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace BookReader.Core.Business
{
    public class AuthService : BaseService<AuthService>, IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<User> _passwordHasher;
        public AuthService(IUserRepository userRepository,
            IPasswordHasher<User> hasher,
            IConfiguration config,
            ILogger<AuthService> logger,
            IHttpContextAccessor httpContextAccessor) : base(config, logger, httpContextAccessor)
        {
            _userRepository = userRepository;
            _passwordHasher = hasher;
        }

        public async Task<ServiceResult<string>> RegisterAsync(
            string email,
            string pass,
            string name,
            string primaryLanguage,
            string learningLanguage,
            CancellationToken token)
        {
            name = name.Trim();
            if (!IsValidRegistrationProfile(
                name,
                primaryLanguage,
                learningLanguage))
            {
                return ServiceResult<string>.Failure("Invalid registration profile");
            }

            var exists = await _userRepository.GetAsync(email, token);

            if (exists != null)
                return ServiceResult<string>.Failure("User already exists");

            var user = new User
            {
                Email = email,
                Name = name,
                RoleId = 1,
                Preferences = new UserPreferences
                {
                    PrimaryLanguage = primaryLanguage,
                    LearningLanguage = learningLanguage
                }
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, pass);
            await _userRepository.AddAsync(user);
            var saved = await _userRepository.GetAsync(user.Email, token);
            if (saved == null)
            {
                return ServiceResult<string>.Failure("Failed to register new user");
            }
            var jwt = GenerateToken(saved);
            return ServiceResult<string>.Success(jwt);
        }

        public async Task<ServiceResult<string>> LoginAsync(string email, string pass, CancellationToken token)
        {
            var user = await _userRepository.GetAsync(email, token);
            if (user == null || user.PasswordHash == null)
                return ServiceResult<string>.Failure("Invalid credentials");

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, pass);
            if (result == PasswordVerificationResult.Failed)
                return ServiceResult<string>.Failure("Invalid credentials");

            var jwt = GenerateToken(user);
            return ServiceResult<string>.Success(jwt);
        }

        public string GenerateToken(User user)
        {
            if (user.Preferences == null)
                throw new InvalidOperationException("User preferences are missing");

            var jwt = _config.GetSection("Jwt");
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.Name),
                new(GeneralConstants.SOURCE_LANG, user.Preferences.PrimaryLanguage),
                new(GeneralConstants.TARGET_LANG, user.Preferences.LearningLanguage),
            };
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(
                    int.Parse(jwt["ExpiresMinutes"]!)),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<ServiceResult<string>> RegisterExternalAsync(
            string email,
            string userIdentifier,
            string name,
            string primaryLanguage,
            string learningLanguage,
            CancellationToken token)
        {
            name = name.Trim();
            if (!IsValidRegistrationProfile(
                name,
                primaryLanguage,
                learningLanguage))
            {
                return ServiceResult<string>.Failure("Invalid registration profile");
            }

            var user = await _userRepository.GetAsync(email, token);
            if (user == null)
            {
                user = new User
                {
                    Email = email,
                    Name = name,
                    RoleId = 1,
                    ExternalId = userIdentifier,
                    Preferences = new UserPreferences
                    {
                        PrimaryLanguage = primaryLanguage,
                        LearningLanguage = learningLanguage
                    }
                };
                await _userRepository.AddAsync(user);
            }

            var existingUser = await _userRepository.GetAsync(user.Email, token);
            if (existingUser == null)
            {
                return ServiceResult<string>.Failure("Failed to register new user");
            }
            var jwt = GenerateToken(existingUser);
            return ServiceResult<string>.Success(jwt);
        }

        public async Task<ServiceResult<string>> LoginExternalAsync(string email, string userIdentifier, CancellationToken token)
        {
            var user = await _userRepository.GetByExternalIdAsync(userIdentifier, token);
            if (user == null || user.ExternalId == null || user.ExternalId != userIdentifier)
                return ServiceResult<string>.Failure("Invalid credentials");

            var jwt = GenerateToken(user);
            return ServiceResult<string>.Success(jwt);
        }

        private static bool IsValidRegistrationProfile(
            string name,
            string primaryLanguage,
            string learningLanguage)
        {
            return !string.IsNullOrWhiteSpace(name)
                && name.Length <= 100
                && IsValidLanguageCode(primaryLanguage)
                && IsValidLanguageCode(learningLanguage)
                && primaryLanguage != learningLanguage;
        }

        private static bool IsValidLanguageCode(string language)
        {
            return !string.IsNullOrWhiteSpace(language)
                && language.Length == 2
                && language.All(char.IsAsciiLetter)
                && language == language.ToLowerInvariant();
        }
    }
}
