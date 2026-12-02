using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Entities;
using BookReader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookReader.Infrastructure.Repositories
{
    public class WordSynonymRepository : BaseRepository, IWordSynonymRepository
    {
        public WordSynonymRepository(AppDbContext context) : base(context)
        {
        }

        public async Task AddAsync(WordSynonym synonym, CancellationToken token)
        {
            await _context.WordSynonyms.AddAsync(synonym, token);
            await SaveChangesAsync(token);
        }

        public async Task AddBatchAsync(IReadOnlyCollection<WordSynonym> synonyms,
            CancellationToken token,
            bool enforceSaving = true)
        {
            foreach (var synonymsChunk in synonyms.Chunk(CHUNK_SIZE))
            {
                await _context.WordSynonyms.AddRangeAsync(synonymsChunk, token);
                if (enforceSaving)
                {
                    await SaveChangesAsync(token);
                }
            }
        }

        public Task<List<WordSynonym>> GetByTranslationIdAsync(int translationId, CancellationToken token) =>
            _context.WordSynonyms
                .AsNoTracking()
                .Where(synonym => synonym.TranslationId == translationId)
                .ToListAsync(token);

        public async Task<bool> DeleteAsync(int id, CancellationToken token)
        {
            var synonym = await _context.WordSynonyms.FindAsync([id], token);
            if (synonym == null)
            {
                return false;
            }

            _context.WordSynonyms.Remove(synonym);
            await SaveChangesAsync(token);
            return true;
        }
    }
}
