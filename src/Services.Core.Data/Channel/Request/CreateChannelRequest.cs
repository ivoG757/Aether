namespace Aether.Services.Core.Data.Channel.Request
{
    public class CreateChannelRequest
    {
        public Guid RealmId { get; set; }
        public Guid CategoryId { get; set; }
        public string ChannelName { get; set; } = string.Empty;
    }
}