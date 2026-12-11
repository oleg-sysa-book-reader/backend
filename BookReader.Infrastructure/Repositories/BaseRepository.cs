
using BookReader.Infrastructure.Persistence;

namespace BookReader.Infrastructure.Repositories;

public abstract class BaseRepository
{
    protected readonly AppDbContext _context;

    protected const int CHUNK_SIZE = 500;

    protected BaseRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task SaveChangesAsync(CancellationToken token)
    {
        return _context.SaveChangesAsync(token);
    }

    public async Task<T> GetByIdAsync<T>(
        int id,
        CancellationToken token)
        where T : class
    {
        var entity = await _context.Set<T>().FindAsync([id], token);

        return entity ?? throw new KeyNotFoundException(
            $"{typeof(T).Name} with id {id} not found.");
    }

    public async Task AddAsync<T>(
        T entity,
        CancellationToken token = default,
        bool enforceSave = true)
        where T : class
    {
        await _context.Set<T>().AddAsync(entity, token);
        if (enforceSave)
            await _context.SaveChangesAsync(token);
    }

    public async Task DeleteAsync<T>(
        int id,
        CancellationToken token = default,
        bool ensureSave = true)
        where T : class
    {
        var entity = await _context.Set<T>().FindAsync([id], token);

        if (entity == null)
            throw new KeyNotFoundException(
                $"{typeof(T).Name} with id {id} not found.");

        _context.Set<T>().Remove(entity);

        if (ensureSave)
            await _context.SaveChangesAsync(token);
    }
}
