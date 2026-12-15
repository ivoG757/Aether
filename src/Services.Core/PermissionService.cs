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

        public async Task<ResponseStatus> CheckChannelPermissionPerRoleAsync(string userId, Guid ChannelId, Guid realmId, RealmPermission permission)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                realmId == Guid.Empty ||
                realmId == Guid.Empty ||
                permission == RealmPermission.None)
            {
                return ResponseStatus.InvalidRequest;
            }

            var access = await _channelRepository
                .AllAsNoTracking()
                .Where(channel => channel.RealmId == realmId && channel.Id == ChannelId)
                .Select(channel => new {

                    IsOwner = channel.Category.Realm.OwnerId == userId,

                    IsActiveMember = channel.Category.Realm.Members.Any(member =>
                    member.UserId == userId &&
                    !member.IsDeleted &&
                    !member.User.IsDeleted),

                    //if a role is explicitly allowed OR if the role is general realm role AND is not explicitly denied

                    IsPermitted = channel.Category.Realm.Members.Any(member =>
                    member.UserId == userId &&
                    !member.IsDeleted &&
                    !member.User.IsDeleted &&
                    member.Roles


                    .Any(rur => rur.Role.ChannelPermissions
                    //is role explicitly allowed
                    .Any(permissionOverride =>
                    permissionOverride.ChannelId == channel.Id &&
                    permissionOverride.RealmId == channel.RealmId &&
                    permissionOverride.AllowedPermissions.HasFlag(permission))

                    ||

                    //is role general realm role AND is not denied
                    rur.Role.Permissions.HasFlag(permission) && !rur.Role.ChannelPermissions.Any(permissionOverride =>
                    permissionOverride.ChannelId == channel.Id &&
                    permissionOverride.RealmId == channel.RealmId && permissionOverride.DeniedPermissions.HasFlag(permission))))
                }).SingleOrDefaultAsync();



            if (access is null || !access.IsActiveMember)
            {
                return ResponseStatus.NotFound;
            }

            return access.IsOwner || access.IsPermitted ? ResponseStatus.Success : ResponseStatus.Forbidden;
        }
        public async Task<ResponseStatus> CheckChannelPermissionAggregateAsync(string userId, Guid ChannelId, Guid realmId, RealmPermission permission)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                realmId == Guid.Empty ||
                realmId == Guid.Empty ||
                permission == RealmPermission.None)
            {
                return ResponseStatus.InvalidRequest;
            }

            var access = await _channelRepository
                .AllAsNoTracking()
                .Where(channel => channel.RealmId == realmId && channel.Id == ChannelId)
                .Select(channel => new {

                    IsOwner = channel.Category.Realm.OwnerId == userId,

                    IsActiveMember = channel.Category.Realm.Members.Any(member =>
                    member.UserId == userId &&
                    !member.IsDeleted &&
                    !member.User.IsDeleted),

                    //if a role is explicitly allowed OR if the role is general realm role AND is not explicitly denied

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
                }).FirstOrDefaultAsync();

            if (access is null || !access.IsActiveMember)
            {
                return ResponseStatus.NotFound;
            }

            return access.IsOwner || access.IsPermitted ? ResponseStatus.Success : ResponseStatus.Forbidden;
        }
    }
}
