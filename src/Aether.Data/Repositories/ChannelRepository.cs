using Aether.Data.Models;
using Aether.Data.Repositories.Common;
using Aether.Data.Repositories.Contracts;

namespace Aether.Data.Repositories
{
    public class ChannelRepository : BaseRepository<BaseChannel>, IChannelRepository
    {
        public ChannelRepository(AetherDbContext context) : base(context)
        {
        }
    }
}
