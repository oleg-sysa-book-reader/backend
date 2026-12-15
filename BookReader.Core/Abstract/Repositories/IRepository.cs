namespace BookReader.Core.Abstract.Repositories
{
    public interface IRepository
    {
        Task SaveChangesAsync(CancellationToken token);
        Task<T> GetByIdAsync<T>(int id, CancellationToken token = default)
        where T : class;

        Task AddAsync<T>(
            T entity,
            CancellationToken token = default,
            bool enforceSave = true)
            where T : class;
        Task AddRangeAsync<T>(
            IEnumerable<T> entities,
            CancellationToken token = default,
            bool enforceSave = true)
            where T : class;

        Task UpdateRangeAsync<T>(
            IEnumerable<T> entities,
            CancellationToken token = default,
            bool enforceSave = true)
            where T : class;

        Task DeleteAsync<T>(
            int id,
            CancellationToken token = default,
            bool ensureSave = true)
            where T : class;
    }
}
