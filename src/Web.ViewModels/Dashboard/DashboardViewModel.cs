namespace Aether.Web.ViewModels.Dashboard
{
    public class DashboardViewModel
    {
        public IEnumerable<RealmInfoViewModel> Realms { get; set; } = new List<RealmInfoViewModel>();

        public int PageNumber { get; set; } = 1;
        public int TotalPages { get; set; }
        public string? SearchTerm { get; set; }

        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
    }
}
