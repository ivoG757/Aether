using Aether.Services.Core.Data.Message.Request;
using Aether.Services.Core.Data.Message.Response;

namespace Aether.Services.Core.Contracts
{
    public interface IMessageService
    {
        /// <summary>
        /// Retrieves a page of messages from a text channel.
        /// The service currently checks for an active membership in the channel's realm;
        /// role-based channel permissions are not yet enforced.
        /// </summary>
        /// <param name="request">Contains the realm ID, channel ID, and pagination settings.</param>
        /// <param name="userId">The identifier of the user requesting the messages.</param>
        /// <returns>A task whose result contains the operation status and retrieved messages.</returns>
        Task<GetChannelMessagesResponse> GetMessagesForChannelAsync(
            GetChannelMessagesRequest request,
            string userId);

        /// <summary>
        /// Creates a message in a text channel.
        /// The service currently checks for an active membership and a non-deleted user account;
        /// role-based channel permissions are not yet enforced.
        /// </summary>
        /// <param name="request">Contains the realm ID, channel ID, and message content.</param>
        /// <param name="userId">The identifier of the user creating the message.</param>
        /// <returns>A task whose result contains the operation status and the created message details.</returns>
        Task<CreateMessageForChannelResponse> CreateMessageForChannelAsync(
            CreateMessageForChannelRequest request,
            string userId);
    }
}
