
using Aether.Data.Repositories.Contracts.Common;

namespace Aether.Data.Repositories.Contracts
{
    /// <summary>
    /// Adds soft-delete operations to the common repository contract.
    /// </summary>
    public interface ISoftDeletableRepository<TEntity> : IRepository<TEntity>
        where TEntity : class, ISoftDeletableEntity
    {
        /// <summary>
        /// Returns a query with EF Core global query filters disabled, so it can include soft-deleted and active entities.
        /// </summary>
        public IQueryable<TEntity> AllWithDeleted();

        /// <summary>
        /// Returns a query without tracking and with EF Core global query filters disabled.
        /// </summary>
        public IQueryable<TEntity> AllWithDeletedAsNoTracking();

        /// <summary>
        /// Sets IsDeleted to true. Call SaveChangesAsync to save the change if EF Core is tracking the entity.
        /// </summary>
        public void SoftDelete(TEntity entity);

        /// <summary>
        /// Sets IsDeleted to false. Call SaveChangesAsync to save the change if EF Core is tracking the entity.
        /// </summary>
        public void Recover(TEntity entity);
    }
}
