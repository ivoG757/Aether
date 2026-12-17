using Aether.Data.Models.Enums;
using Aether.Services.Core.Data;

namespace Aether.Services.Core.Contracts
{
    public interface IPermissionService
    {
        /// <summary>
        /// Checks whether a user has the required permission within a realm.
        /// </summary>
        /// <remarks>
        /// Only active realm members can pass the authorization check.
        /// The realm owner and members with the Administrator permission
        /// bypass the individual permission requirement.
        /// </remarks>
        /// <param name="userId">The identifier of the user whose access is being checked.</param>
        /// <param name="realmId">The identifier of the realm in which access is being checked.</param>
        /// <param name="permission">The required permission flag.</param>
        /// <returns>
        /// <see cref="ResponseStatus.Success"/> if the user is authorized;
        /// <see cref="ResponseStatus.Forbidden"/> if the user is an active member
        /// but lacks the required permission;
        /// <see cref="ResponseStatus.NotFound"/> if the realm or active membership
        /// cannot be found;
        /// <see cref="ResponseStatus.InvalidRequest"/> if any argument is invalid.
        /// </returns>
        Task<ResponseStatus> CheckRealmPermissionAsync(
            string userId,
            Guid realmId,
            RealmPermission permission);

        /// <summary>
        /// Checks whether a user has the required permission within a channel.
        /// </summary>
        /// <remarks>
        /// Only active realm members can pass the authorization check.
        /// The realm owner and members with the Administrator permission
        /// bypass channel-level permission evaluation.
        ///
        /// For other members, permissions are evaluated across all assigned roles:
        /// <list type="bullet">
        /// <item>
        /// An explicit channel allow on any assigned role grants access.
        /// </item>
        /// <item>
        /// If no explicit allow exists, a realm-level permission grants access
        /// only when no assigned role explicitly denies that permission
        /// in the channel.
        /// </item>
        /// <item>
        /// If neither condition is satisfied, access is denied.
        /// </item>
        /// </list>
        ///
        /// Explicit channel allows take precedence over channel denials,
        /// while channel denials take precedence over inherited realm permissions.
        /// </remarks>
        /// <param name="userId">The identifier of the user whose access is being checked.</param>
        /// <param name="channelId">The identifier of the channel in which access is being checked.</param>
        /// <param name="realmId">The identifier of the realm to which the channel belongs.</param>
        /// <param name="permission">The permission flag being evaluated.</param>
        /// <returns>
        /// <see cref="ResponseStatus.Success"/> if the user is authorized;
        /// <see cref="ResponseStatus.Forbidden"/> if the user is an active member
        /// but lacks the required permission;
        /// <see cref="ResponseStatus.NotFound"/> if the channel or active membership
        /// cannot be found;
        /// <see cref="ResponseStatus.InvalidRequest"/> if any argument is invalid.
        /// </returns>
        Task<ResponseStatus> CheckChannelPermissionAsync(
            string userId,
            Guid channelId,
            Guid realmId,
            RealmPermission permission);

        /// <summary>
        /// Retrieves the identifiers of channels within a realm that a user is permitted to access
        /// with the specified permission.
        /// </summary>
        /// <remarks>
        /// Only active realm members are considered.
        /// The realm owner and members with the Administrator permission bypass
        /// channel-level permission evaluation.
        ///
        /// For other members, permissions are evaluated across all assigned roles:
        /// <list type="bullet">
        /// <item>
        /// An explicit channel allow on any assigned role grants access.
        /// </item>
        /// <item>
        /// If no explicit allow exists, a realm-level permission grants access
        /// only if no assigned role explicitly denies that permission in the channel.
        /// </item>
        /// <item>
        /// If neither condition is satisfied, the channel is excluded from the result.
        /// </item>
        /// </list>
        ///
        /// Explicit channel allows take precedence over channel denials,
        /// while channel denials take precedence over inherited realm permissions.
        /// </remarks>
        /// <param name="userId">The identifier of the user whose channel access is being evaluated.</param>
        /// <param name="realmId">The identifier of the realm whose channels are being evaluated.</param>
        /// <param name="permission">The permission flag required to access the channels.</param>
        /// <returns>A readonly collection of identifiers for channels where the user has the specified permission.</returns>
        Task<IReadOnlyCollection<Guid>> GetPermittedChannelIdsAsync(
            string userId,
            Guid realmId,
            RealmPermission permission);
    }
}
