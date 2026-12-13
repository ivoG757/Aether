using Aether.Data.Models.Enums;
using Aether.Data.Repositories.Contracts;
using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Aether.Services.Core
{
    public class PermissionService : IPermissionService
    {
        private readonly IRealmRepository _realmRepository;

        public PermissionService(IRealmRepository realmRepository)
        {
            _realmRepository = realmRepository;
        }

        public async Task<ResponseStatus> CheckRealmPermissionAsync(
            string userId,
            Guid realmId,
            RealmPermission permission)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                realmId == Guid.Empty ||
                permission == RealmPermission.None)
            {
                return ResponseStatus.InvalidRequest;
            }

            var access = await _realmRepository
                .AllAsNoTracking()
                .Where(realm => realm.Id == realmId)
                .Select(realm => new
                {
                    IsOwner = realm.OwnerId == userId,
                    IsActiveMember = realm.Members.Any(member =>
                    member.UserId == userId &&
                    !member.IsDeleted &&
                    !member.User.IsDeleted),

                    HasPermission = realm.Members.Any(member =>
                    member.UserId == userId &&
                    !member.IsDeleted &&
                    !member.User.IsDeleted &&
                    member.Roles.Any(assignment =>
                    (assignment.Role.Permissions & permission) == permission ||
                    (assignment.Role.Permissions & RealmPermission.Administrator)
                        != RealmPermission.None))

                })
                .SingleOrDefaultAsync();

            if (access is null || !access.IsActiveMember)
            {
                return ResponseStatus.NotFound;
            }

            return (access.IsOwner || access.HasPermission) ? ResponseStatus.Success : ResponseStatus.Forbidden;
        }
    }
}
