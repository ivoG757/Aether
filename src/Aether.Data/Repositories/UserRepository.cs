using Aether.Data.Common.Enums;
using Aether.Data.Models;
using Aether.Data.Repositories.Common;
using Aether.Data.Repositories.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aether.Data.Repositories
{
    public class UserRepository : BaseRepository<ApplicationUser>, IUserRepository
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<UserRepository> _logger;

        public UserRepository(
            AetherDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<UserRepository> logger)
            : base(context)
        {
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<UserRepositoryStatus> GetActiveUserStatusAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return UserRepositoryStatus.InvalidRequest;
            }

            try
            {
                bool isActive = await AllAsNoTracking()
                    .AnyAsync(user => user.Id == userId && !user.IsDeleted);

                return isActive
                    ? UserRepositoryStatus.Success
                    : UserRepositoryStatus.NotFound;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to find active user {UserId}", userId);
                return UserRepositoryStatus.GeneralError;
            }
        }

        public async Task<UserRepositoryStatus> SetUsernameAsync(string userId, string username)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(username))
            {
                return UserRepositoryStatus.InvalidRequest;
            }

            try
            {
                ApplicationUser? user = await _userManager.FindByIdAsync(userId);
                if (user is null || user.IsDeleted)
                {
                    return UserRepositoryStatus.NotFound;
                }

                IdentityResult result = await _userManager.SetUserNameAsync(user, username);
                if (result.Succeeded)
                {
                    return UserRepositoryStatus.Success;
                }

                _logger.LogWarning(
                    "Could not update username for user {UserId}: {Errors}",
                    userId,
                    string.Join(", ", result.Errors.Select(error => error.Code)));

                return result.Errors.Any(error =>
                    error.Code is "DuplicateUserName" or "InvalidUserName")
                    ? UserRepositoryStatus.InvalidRequest
                    : UserRepositoryStatus.GeneralError;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to update username for user {UserId}", userId);
                return UserRepositoryStatus.GeneralError;
            }
        }

        public async Task<UserRepositoryStatus> SoftDeleteAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return UserRepositoryStatus.InvalidRequest;
            }

            try
            {
                ApplicationUser? user = await _userManager.FindByIdAsync(userId);
                if (user is null)
                {
                    return UserRepositoryStatus.NotFound;
                }

                user.IsDeleted = true;
                IdentityResult result = await _userManager.UpdateSecurityStampAsync(user);
                if (result.Succeeded)
                {
                    return UserRepositoryStatus.Success;
                }

                _logger.LogError(
                    "Failed to soft-delete user {UserId}: {Errors}",
                    userId,
                    string.Join(", ", result.Errors.Select(error => error.Code)));

                return UserRepositoryStatus.GeneralError;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to soft-delete user {UserId}", userId);
                return UserRepositoryStatus.GeneralError;
            }
        }
    }
}
