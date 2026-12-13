namespace Aether.Data.Repositories.Contracts.Common
{
    /// <summary>
    /// Provides common query and database-change operations for an entity type.
    /// </summary>
    public interface IRepository<TEntity>
       where TEntity : class
    {
        /// <summary>
        /// Returns a query for entities. EF Core tracks the returned entities by default,
        /// and configured global query filters still apply.
        /// </summary>
        public IQueryable<TEntity> All();

        /// <summary>
        /// Returns a query without tracking its entity results. Configured global query filters still apply.
        /// </summary>
        public IQueryable<TEntity> AllAsNoTracking();

        /// <summary>
        /// Adds an entity to the DbContext, but does not save it to the database.
        /// </summary>
        public Task AddAsync(TEntity entity);

        /// <summary>
        /// Adds entities to the DbContext, but does not save them to the database.
        /// </summary>
        public Task AddRangeAsync(IEnumerable<TEntity> entityCollection);

        /// <summary>
        /// Marks an entity as changed in the DbContext. Call SaveChangesAsync to save the change.
        /// </summary>
        public void Update(TEntity entity);

        /// <summary>
        /// Marks entities as changed in the DbContext. Call SaveChangesAsync to save the changes.
        /// </summary>
        public void UpdateRange(IEnumerable<TEntity> entityCollection);

        /// <summary>
        /// Marks an entity for physical deletion. Call SaveChangesAsync to apply the deletion.
        /// </summary>
        public void Remove(TEntity entity);

        /// <summary>
        /// Marks entities for physical deletion. Call SaveChangesAsync to apply the deletions.
        /// </summary>
        public void RemoveRange(IEnumerable<TEntity> entityCollection);

        /// <summary>
        /// Saves all pending changes in the DbContext, including changes made through other repositories using the same context.
        /// </summary>
        Task<int> SaveChangesAsync();
    }
}
