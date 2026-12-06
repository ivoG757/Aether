using Aether.Data.Models;
using Aether.Data.Repositories.Common;

namespace Aether.Data.Repositories.Contracts
{
    public class VoiceChannelRepository : BaseRepository<VoiceChannel>, IVoiceChannelRepository
    {
        public VoiceChannelRepository(AetherDbContext context) : base(context)
        {
        }
    }
}
