using Aether.Services.Core.Data;

namespace Aether.Services.Core.Data.Channel.Response
{
    public class CreateChannelResponse
    {
        public Guid? ChannelId { get; set; }
        public ResponseStatus Status { get; set; }
    }
}