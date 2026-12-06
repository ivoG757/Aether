using Aether.GCommon.Validation;
using System.ComponentModel.DataAnnotations;

namespace Aether.Services.Core.Data.Channel.Request
{
    public class CreateChannelRequest
    {
        public Guid RealmId { get; set; }
        public Guid CategoryId { get; set; }
        public ChannelType ChannelType { get; set; }

        [Required]
        [StringLength(ChannelValidationConstants.NameMaxLength, MinimumLength = ChannelValidationConstants.NameMinLength)]
        public string ChannelName { get; set; } = string.Empty;
    }
}