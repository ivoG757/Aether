using Aether.Web.ViewModels.Realm;

namespace Aether.Web.ViewModels.Category
{
    public class DeleteCategoryModalViewModel : IRealmPageViewModel
    {
        public Guid RealmId { get; set; }
        public Guid CategoryId { get; set; }
    }
}
