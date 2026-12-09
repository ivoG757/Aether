namespace Services.Core.Data.Category.Request
{
    public class DeleteCategoryRequest
    {
        public Guid RealmId { get; set; }
        public Guid CategoryId { get; set; }
    }
}
