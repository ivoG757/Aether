using Aether.Data.Models.Enums;
using Aether.Services.Core.Data;

namespace Aether.Services.Core.Contracts
{
    public interface IPermissionService
    {
        /// <summary>
        /// Checks whether an active realm member has the required realm-level permission.
        /// The realm owner and a member with the Administrator permission are allowed to proceed.
        /// </summary>
        /// <param name="userId">The identifier of the user whose permission is being checked.</param>
        /// <param name="realmId">The identifier of the realm in which to check the permission.</param>
        /// <param name="permission">The required realm-level permission.</param>
        /// <returns>
        /// A task whose result is <see cref="ResponseStatus.Success"/> when access is allowed,
        /// <see cref="ResponseStatus.Forbidden"/> when the active member lacks the permission,
        /// <see cref="ResponseStatus.NotFound"/> when the realm or active membership is unavailable,
        /// or <see cref="ResponseStatus.InvalidRequest"/> when an argument is invalid.
        /// </returns>
        Task<ResponseStatus> CheckRealmPermissionAsync(
            string userId,
            Guid realmId,
            RealmPermission permission);

        Task<ResponseStatus> CheckChannelPermissionPerRoleAsync(
            string userId,
            Guid ChannelId,
            Guid realmId,
            RealmPermission permission);

        Task<ResponseStatus> CheckChannelPermissionAggregateAsync(
            string userId,
            Guid ChannelId,
            Guid realmId,
            RealmPermission permission);
    }
}
