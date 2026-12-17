using Aether.Web.ViewModels.Category;

namespace Aether.Web.ViewModels.Realm
{
    public class RealmStructureViewModel
    {
        public Guid RealmId { get; set; }
        public string Name { get; set; } = null!;
        public string? Icon { get; set; }
        public bool CanManageCategories { get; set; }
        public bool CanManageChannels { get; set; }
        public string? InviteCode { get; set; }
        public ICollection<CategoryViewModel> Categories { get; set; } = new List<CategoryViewModel>();
    }
}
