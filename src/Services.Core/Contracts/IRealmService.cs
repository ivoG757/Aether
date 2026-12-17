using Aether.Services.Core.Data.Realm.Request;
using Aether.Services.Core.Data.Realm.Response;

namespace Aether.Services.Core.Contracts
{
    public interface IRealmService
    {
        /// <summary>
        /// Creates a realm and adds the specified user as its owner and initial member.
        /// </summary>
        /// <param name="request">Contains the realm's creation details.</param>
        /// <param name="userId">The identifier of the user creating the realm.</param>
        /// <returns>A task whose result contains the operation status and, on success, the new realm ID.</returns>
        Task<CreateRealmResponse> CreateAsync(CreateRealmRequest request, string userId);

        /// <summary>
        /// Retrieves a realm's categories and channel navigation items for a user with an active membership.
        /// Only channels where the user has the ViewChannel permission are included in the structure.
        /// </summary>
        /// <param name="realmId">The identifier of the realm to retrieve.</param>
        /// <param name="userId">The identifier of the requesting user.</param>
        /// <returns>A task whose result contains the operation status and realm structure.</returns>
        Task<GetStructureResponse> GetStructureAsync(Guid realmId, string userId);

        /// <summary>
        /// Selects a text channel the user can view, or the first visible text channel by position when no channel is specified.
        /// </summary>
        /// <param name="request">Contains the realm ID and an optional channel ID.</param>
        /// <param name="userId">The identifier of the requesting user.</param>
        /// <returns>A task whose result contains the operation status and selected channel details, if they are available.</returns>
        Task<GetChannelChatResponse> GetChannelChatAsync(GetChannelChatRequest request, string userId);

        /// <summary>
        /// Gets the realm name for a valid invite code without joining the realm.
        /// </summary>
        Task<GetRealmInvitePreviewResponse> GetInvitePreviewAsync(string code, string userId);

        /// <summary>
        /// Adds an active user to the realm identified by an invite code.
        /// </summary>
        Task<JoinRealmResponse> JoinByInviteCodeAsync(string code, string userId);
    }
}
