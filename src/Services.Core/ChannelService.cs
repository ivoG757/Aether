using Aether.Services.Core.Contracts;
using Aether.Services.Core.Data.Channel.Request;
using Aether.Services.Core.Data.Channel.Response;

namespace Aether.Services.Core
{
    public class ChannelService : IChannelService
    {
        public Task<CreateChannelResponse> CreateChannelAsync(CreateChannelRequest request, string userId)
        {
            throw new NotImplementedException("Channel creation has not been implemented yet.");
        }
    }
}