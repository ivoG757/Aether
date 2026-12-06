using Aether.GCommon.Validation;
using Aether.Web.ViewModels.Realm;
using System.ComponentModel.DataAnnotations;

namespace Aether.Web.ViewModels.Category
{
    public class CreateChannelInputModel : IRealmPageViewModels
    {
        public Guid CategoryId { get; set; }
        public Guid RealmId { get; set; }

        [Required]
        public string ChannelType { get; set; } = null!;

        [Required]
        [Display(Name = "Channel name")]
        [StringLength(ChannelValidationConstants.NameMaxLength,
           MinimumLength = ChannelValidationConstants.NameMinLength)]
        public string ChannelName { get; set; } = null!;
    }
}
