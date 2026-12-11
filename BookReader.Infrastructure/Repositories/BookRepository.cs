using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Models.Entities;
using BookReader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookReader.Infrastructure.Repositories
{
    public class BookRepository : BaseRepository, IBookRepository
    {
        public BookRepository(AppDbContext context) : base(context)
        {
        }
        public async Task<IReadOnlyCollection<Book>> GetByUserIdAsync(int userId, CancellationToken token) =>
            await _context.Books.Where(b => b.UserId == userId && !b.Deleted).ToListAsync(token);

        public async Task<Book?> GetByUserAndFileNameAsync(int userId, string fileName, CancellationToken token) =>
            await _context.Books.FirstOrDefaultAsync(b => !b.Deleted && b.UserId == userId && b.OriginalFileName == fileName, token);

        public Task<Book?> GetByIdAsync(int bookId, CancellationToken token) =>
            _context.Books.FirstOrDefaultAsync(b => !b.Deleted && b.Id == bookId, token);

    }
}
