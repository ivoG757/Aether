namespace Aether.Data.Common.Models
{
    public interface ISoftDeletableEntity
    {
        bool IsDeleted { get; set; }
    }
}
