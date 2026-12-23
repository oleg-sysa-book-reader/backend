using BookReader.Core.Models;
using BookReader.Core.Models.DTO.Users;

namespace BookReader.Core.Abstract.Services
{
    public interface IUserService
    {
        Task<ServiceResult<UserInfoDTO>> GetUserInfo(CancellationToken token);
    }
}
