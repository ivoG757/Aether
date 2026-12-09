namespace Aether.Web.ViewModels.Realm
{
    public class RealmChatViewModel : IRealmPageViewModel
    {
        public Guid RealmId { get; init; }
        public string ChannelName { get; init; } = string.Empty;
        public Guid ChannelId { get; init; }
    }
}
