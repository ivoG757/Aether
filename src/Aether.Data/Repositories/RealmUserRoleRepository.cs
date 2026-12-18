using Aether.Data.Models;
using Aether.Data.Repositories.Common;
using Aether.Data.Repositories.Contracts;

namespace Aether.Data.Repositories
{
    public class RealmUserRoleRepository : BaseRepository<RealmUserRole>, IRealmUserRoleRepository
    {
        public RealmUserRoleRepository(AetherDbContext context) : base(context)
        {
        }
    }
}
