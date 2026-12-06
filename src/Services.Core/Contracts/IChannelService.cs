using Aether.Services.Core.Data.Channel.Request;
using Aether.Services.Core.Data.Channel.Response;

namespace Aether.Services.Core.Contracts
{
    public interface IChannelService
    {
        Task<CreateChannelResponse> CreateChannelAsync(CreateChannelRequest request, string userId);
    }
}