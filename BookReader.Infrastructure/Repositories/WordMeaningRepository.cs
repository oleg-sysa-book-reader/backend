using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Models.Entities;
using BookReader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookReader.Infrastructure.Repositories
{
    public class WordMeaningRepository : BaseRepository, IWordMeaningRepository
    {
        public WordMeaningRepository(AppDbContext context) : base(context)
        {
        }

        public async Task AddBatchAsync(List<WordMeaning> meanings, CancellationToken token, bool enforceSaving = true)
        {
            foreach (var meaningssChunk in meanings.Chunk(CHUNK_SIZE))
            {
                await _context.WordMeanings.AddRangeAsync(meaningssChunk, token);
                if (enforceSaving)
                {
                    await SaveChangesAsync(token);
                }
            }
        }

        public Task<List<WordMeaning>> GetByTranslationIdAsync(int translationId, CancellationToken token) =>
            _context.WordMeanings
                .AsNoTracking()
                .Where(m => m.TranslationId == translationId)
                .ToListAsync(token);
    }
}
