using System.ComponentModel.DataAnnotations;
using Aether.GCommon.Validation;

namespace Aether.Data.Models
{
    public class TextChannel : BaseChannel
    {
        [MaxLength(ChannelValidationConstants.DescriptionMaxLength)]
        public string? Description { get; set; }
        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }
}
