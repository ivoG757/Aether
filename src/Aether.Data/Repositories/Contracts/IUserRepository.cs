using Aether.Data.Common.Enums;
using Aether.Data.Models;
using Aether.Data.Repositories.Contracts.Common;

namespace Aether.Data.Repositories.Contracts
{
    public interface IUserRepository : IRepository<ApplicationUser>
    {
        Task<UserRepositoryStatus> GetActiveUserStatusAsync(string userId);
        Task<UserRepositoryStatus> SetUsernameAsync(string userId, string username);
        Task<UserRepositoryStatus> SoftDeleteAsync(string userId);
    }
}
