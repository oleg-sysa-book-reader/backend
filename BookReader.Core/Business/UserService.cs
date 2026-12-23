using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Users;
using BookReader.Core.Models.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookReader.Core.Business
{
    public class UserService : BaseService<UserService>, IUserService
    {
        private readonly IUserRepository _userRepository;
        public UserService(
            IUserRepository userRepository,
            IConfiguration config,
            ILogger<UserService> logger,
            IHttpContextAccessor httpContextAccessor) : base(config, logger, httpContextAccessor)
        {
            _userRepository = userRepository;
        }

        public async Task<ServiceResult<UserInfoDTO>> GetUserInfo(CancellationToken token)
        {
            var userEntity = await _userRepository.GetFullModelByIdAsync(UserId, token);
            if (userEntity == null || userEntity.Preferences == null)
                return ServiceResult<UserInfoDTO>.Failure("Can not find data by current user");

            var model = new UserInfoDTO(userEntity.Name, userEntity.Email, userEntity.Preferences.PrimaryLanguage, userEntity.Preferences.LearningLanguage);
            return ServiceResult<UserInfoDTO>.Success(model);
        }
    }
}
