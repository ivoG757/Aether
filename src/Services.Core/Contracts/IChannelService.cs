using Aether.Services.Core.Data.Channel.Request;
using Aether.Services.Core.Data.Channel.Response;

namespace Aether.Services.Core.Contracts
{
    public interface IChannelService
    {
        /// <summary>
        /// Creates a text or voice channel in the specified category.
        /// The requester must be an active realm member with the ManageChannels permission,
        /// unless they are the realm owner or have the Administrator permission.
        /// </summary>
        /// <param name="request">Contains the realm ID, category ID, channel type, and channel name.</param>
        /// <param name="userId">The identifier of the user creating the channel.</param>
        /// <returns>A task whose result contains the operation status and, on success, the new channel ID.</returns>
        Task<CreateChannelResponse> CreateChannelAsync(
            CreateChannelRequest request,
            string userId);
    }
}
