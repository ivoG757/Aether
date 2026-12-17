using System.ComponentModel.DataAnnotations;
using Aether.GCommon.Validation;

namespace Aether.Data.Models
{
    public abstract class BaseChannel
    {
        [Key]
        public Guid Id { get; set; }
        public int Position { get; set; }

        [Required]
        [MaxLength(ChannelValidationConstants.NameMaxLength)]
        public string Name { get; set; } = null!;

        public Guid RealmId { get; set; }
        public Guid CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public string? Icon { get; set; }
        public ICollection<ChannelPermission> PermissionOverrides { get; set; } = new HashSet<ChannelPermission>();
    }
}
