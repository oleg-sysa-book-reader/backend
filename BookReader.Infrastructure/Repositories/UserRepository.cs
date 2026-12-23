using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Models.Entities;
using BookReader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookReader.Infrastructure.Repositories
{
    public class UserRepository : BaseRepository, IUserRepository
    {
        public UserRepository(AppDbContext context) : base(context)
        {
        }

        public async Task AddAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }

        public async Task<User?> GetAsync(string email, CancellationToken token) =>
            await _context.Users
                .Include(x => x.Role)
                .Include(x => x.Preferences)
                .FirstOrDefaultAsync(u => u.Email == email, token);

        public async Task<User?> GetByExternalIdAsync(string id, CancellationToken token) =>
            await _context.Users
                .Include(x => x.Role)
                .Include(x => x.Preferences)
                .FirstOrDefaultAsync(u => u.ExternalId == id, token);

        public async Task<User?> GetFullModelByIdAsync(int id, CancellationToken token)=>
              await _context.Users
                .Include(x => x.Role)
                .Include(x => x.Preferences)
                .FirstOrDefaultAsync(u => u.Id == id, token);
    }
}
