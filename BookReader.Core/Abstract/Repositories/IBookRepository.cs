using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Repositories
{
    public interface IBookRepository : IRepository
    {
        Task<IReadOnlyCollection<Book>> GetByUserIdAsync(int userId, CancellationToken token);
        Task<Book?> GetByUserAndFileNameAsync(int userId, string fileName, CancellationToken token);
    }
}
