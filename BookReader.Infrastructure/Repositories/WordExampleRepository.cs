using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Entities;
using BookReader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookReader.Infrastructure.Repositories
{
    public class WordExampleRepository : BaseRepository, IWordExampleRepository
    {
        public WordExampleRepository(AppDbContext context) : base(context)
        {
        }

        public async Task AddAsync(WordExample example, CancellationToken token)
        {
            await _context.WordExamples.AddAsync(example, token);
            await SaveChangesAsync(token);
        }

        public async Task AddBatchAsync(IReadOnlyCollection<WordExample> examples,
            CancellationToken token,
            bool enforceSaving = true)
        {
            foreach (var examplesChunk in examples.Chunk(CHUNK_SIZE))
            {
                await _context.WordExamples.AddRangeAsync(examplesChunk, token);
                if (enforceSaving)
                {
                    await SaveChangesAsync(token);
                }
            }
        }

        public Task<List<WordExample>> GetByTranslationIdAsync(int translationId, CancellationToken token) =>
            _context.WordExamples
                .AsNoTracking()
                .Where(example => example.TranslationId == translationId)
                .ToListAsync(token);

        public async Task<bool> DeleteAsync(int id, CancellationToken token)
        {
            var example = await _context.WordExamples.FindAsync([id], token);
            if (example == null)
            {
                return false;
            }

            _context.WordExamples.Remove(example);
            await SaveChangesAsync(token);
            return true;
        }
    }
}
