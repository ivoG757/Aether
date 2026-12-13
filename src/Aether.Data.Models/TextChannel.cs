namespace Aether.Data.Models
{
    public class TextChannel : BaseChannel
    {
        public string? Description { get; set; }
        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }
}
