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
        private readonly IChannelRepository _channelRepository;

        public PermissionService(
            IRealmRepository realmRepository,
            IChannelRepository channelRepository)
        {
            _channelRepository = channelRepository;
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


        public async Task<ResponseStatus> CheckChannelPermissionAsync(string userId, Guid ChannelId, Guid realmId, RealmPermission permission)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                realmId == Guid.Empty ||
                ChannelId == Guid.Empty ||
                permission == RealmPermission.None)
            {
                return ResponseStatus.InvalidRequest;
            }

            var access = await BuildChannelAccessQuery(userId, realmId, permission)
                .FirstOrDefaultAsync(channel => channel.ChannelId == ChannelId);

            if (access is null || !access.IsActiveMember)
            {
                return ResponseStatus.NotFound;
            }

            return access.IsOwner || access.IsAdministrator || access.IsPermitted ? ResponseStatus.Success : ResponseStatus.Forbidden;
        }
        public async Task<IReadOnlyCollection<Guid>> GetPermittedChannelIdsAsync(string userId, Guid realmId, RealmPermission permission)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                realmId == Guid.Empty || 
                permission == RealmPermission.None)
            {
                return Array.Empty<Guid>();
            }

            return await BuildChannelAccessQuery(userId, realmId, permission)
                .Where(channel => channel.IsActiveMember && 
                (channel.IsOwner || channel.IsAdministrator || channel.IsPermitted))
                .Select(channel => channel.ChannelId)
                .ToListAsync();
        }

        private IQueryable<ChannelAccessProjection> BuildChannelAccessQuery(string userId, Guid realmId, RealmPermission permission)
        {
            return _channelRepository
                .AllAsNoTracking()
                .Where(channel => channel.RealmId == realmId)
                .Select(channel => new ChannelAccessProjection
                {
                    ChannelId = channel.Id,

                    IsOwner = channel.Category.Realm.OwnerId == userId,

                    IsActiveMember = channel.Category.Realm.Members.Any(member =>
                    member.UserId == userId &&
                    !member.IsDeleted &&
                    !member.User.IsDeleted),

                    IsAdministrator = channel.Category.Realm.Members.Any(member =>
                    member.UserId == userId &&
                    !member.IsDeleted &&
                    !member.User.IsDeleted &&
                    member.Roles.Any(assignment =>
                        (assignment.Role.Permissions & RealmPermission.Administrator) != RealmPermission.None)),

                    IsPermitted = channel.Category.Realm.Members.Any(m =>
                   m.UserId == userId &&
                   !m.IsDeleted &&
                   !m.User.IsDeleted &&
                   (m.Roles.Any(rur =>
                       rur.Role.ChannelPermissions.Any(p =>
                       p.ChannelId == channel.Id &&
                       p.RealmId == channel.RealmId &&


                       //is role explicitly allowed
                       p.AllowedPermissions.HasFlag(permission) && !p.DeniedPermissions.HasFlag(permission)))
                       ||

                   // is role general realm role AND is it not denied
                   (m.Roles.Any(rur =>
                       rur.Role.Permissions.HasFlag(permission)) && !m.Roles.Any(rur =>
                       rur.Role.ChannelPermissions.Any(p =>
                       p.ChannelId == channel.Id &&
                       p.RealmId == channel.RealmId &&
                       p.DeniedPermissions.HasFlag(permission))))))
                });
        }

        private sealed class ChannelAccessProjection
        {
            public Guid ChannelId { get; set; }
            public bool IsOwner { get; set; }
            public bool IsActiveMember { get; set; }
            public bool IsAdministrator { get; set; }
            public bool IsPermitted { get; set; }
        }
    }
}
