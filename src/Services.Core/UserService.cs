using Aether.Data.Models;
using Aether.Data.Common.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.GCommon.Validation;
using Aether.GCommon.Pagination;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Aether.Services.Core.Data.User.Request;
using Aether.Services.Core.Data.User.Response;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aether.Services.Core
{
    public class UserService : IUserService
    {
        private readonly IRealmUserRepository _realmUserRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<UserService> _logger;

        public UserService(
            IRealmUserRepository realmUserRepository,
            IUserRepository userRepository,
            ILogger<UserService> logger)
        {
            _realmUserRepository = realmUserRepository;
            _userRepository = userRepository;
            _logger = logger;
        }

        public async Task<IReadOnlyCollection<JoinedRealmsResponse>> GetJoinedRealmsInfoAsync(
            GetJoinedRealmsRequest request,
            string userId)
        {
            int skip = Math.Max(request.Skip, 0);
            int take = Math.Clamp(request.Take, 1, PaginationConstants.MaximumRealmPageSize);

            return await GetActiveMembershipsForUser(userId, request.SearchTerm)
                .OrderBy(membership => membership.JoinedAt)
                .ThenBy(membership => membership.RealmId)
                .Skip(skip)
                .Take(take)
                .Select(membership => new JoinedRealmsResponse
                {
                    Id = membership.Realm.Id,
                    Name = membership.Realm.Name,
                    Icon = membership.Realm.Icon,
                    Description = membership.Realm.Description,
                    MemberCount = membership.Realm.Members.Count(member =>
                        !member.IsDeleted && !member.User.IsDeleted)
                })
                .ToArrayAsync();
        }

        public Task<int> GetJoinedRealmsCountAsync(string userId, string? searchTerm)
        {
            return GetActiveMembershipsForUser(userId, searchTerm).CountAsync();
        }

        private IQueryable<RealmUser> GetActiveMembershipsForUser(string userId, string? searchTerm)
        {
            IQueryable<RealmUser> memberships = _realmUserRepository
                .AllAsNoTracking()
                .Where(membership =>
                    membership.UserId == userId &&
                    !membership.IsDeleted &&
                    !membership.User.IsDeleted);

            string normalizedSearchTerm = searchTerm?.Trim() ?? string.Empty;
            if (normalizedSearchTerm.Length == 0)
            {
                return memberships;
            }

            return memberships.Where(membership =>
                membership.Realm.Name.Contains(normalizedSearchTerm) ||
                (membership.Realm.Description != null &&
                 membership.Realm.Description.Contains(normalizedSearchTerm)));
        }

        public async Task<ResponseStatus> UpdateUsernameAsync(string userId, string username)
        {
            string trimmedUsername = username?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(userId) ||
                trimmedUsername.Length < UserValidationConstants.UsernameMinLength ||
                trimmedUsername.Length > UserValidationConstants.UsernameMaxLength)
            {
                return ResponseStatus.InvalidRequest;
            }

            try
            {
                UserRepositoryStatus status = await _userRepository.SetUsernameAsync(userId, trimmedUsername);
                return MapUserRepositoryStatus(status);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to update username for user {UserId}", userId);
                return ResponseStatus.GeneralError;
            }
        }

        public async Task<ResponseStatus> SoftDeleteAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ResponseStatus.InvalidRequest;
            }

            try
            {
                UserRepositoryStatus status = await _userRepository.SoftDeleteAsync(userId);
                return MapUserRepositoryStatus(status);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to soft-delete user {UserId}", userId);
                return ResponseStatus.GeneralError;
            }
        }

        private static ResponseStatus MapUserRepositoryStatus(UserRepositoryStatus status)
        {
            return status switch
            {
                UserRepositoryStatus.Success => ResponseStatus.Success,
                UserRepositoryStatus.InvalidRequest => ResponseStatus.InvalidRequest,
                UserRepositoryStatus.NotFound => ResponseStatus.NotFound,
                _ => ResponseStatus.GeneralError
            };
        }
    }
}
