using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Models.Entities;
using BookReader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookReader.Infrastructure.Repositories
{
    public class LearningRepository : BaseRepository, ILearningRepository
    {
        public LearningRepository(AppDbContext context) : base(context)
        {
        }

        public async Task AddWordsBatchAsync(IReadOnlyCollection<LearningWord> learningWords, CancellationToken token, bool enforceSaving = true)
        {
            if (learningWords.Count == 0)
                return;

            _context.LearningWords.AddRange(learningWords);
            if (enforceSaving)
            {
                await _context.SaveChangesAsync(token);
            }
        }

        public async Task<bool> DeleteWordAsync(int userId, int learningWordId, CancellationToken token)
        {
            var learningWord = await _context.LearningWords
                .FirstOrDefaultAsync(word => word.Id == learningWordId && word.UserId == userId, token);
            if (learningWord == null)
                return false;

            _context.LearningWords.Remove(learningWord);
            await _context.SaveChangesAsync(token);
            return true;
        }

        public async Task<LearningWord> GetLearningModelByIdAsync(int userId, int id, CancellationToken token)
        {
            var entity = await _context
                .Set<LearningWord>()
                .Include(lw => lw.Translation)
                    .ThenInclude(translation => translation.Meanings)
                        .ThenInclude(meaning => meaning.Examples)
                .Include(lw => lw.Translation)
                    .ThenInclude(translation => translation.Meanings)
                        .ThenInclude(meaning => meaning.Synonyms)
                .AsSplitQuery()
                .FirstOrDefaultAsync(lw => lw.Id == id && lw.UserId == userId, token);

            if (entity == null)
            {
                throw new KeyNotFoundException(
                    $"LearningWord with id {id} not found.");
            }

            return entity;
        }

        public async Task<int?> GetLatestLearningWordIdAsync(int userId, CancellationToken token)
        {
            return await _context.LearningWords
                .Where(word => word.UserId == userId)
                .OrderByDescending(word => word.Id)
                .Select(word => (int?)word.Id)
                .FirstOrDefaultAsync(token);
        }

        public async Task<List<LearningWord>> GetLearningWords(int userId, CancellationToken token, int? translationId = null) =>
            await _context.LearningWords
                .Where(lw => lw.UserId == userId && (translationId == null || translationId == lw.TranslationId))
                .ToListAsync(token);

        public async Task<List<LearningWord>> GetLearningWordsWithValues(int userId, CancellationToken token, int? translationId = null)
        {
            return await _context.Set<LearningWord>()
                .Include(lw => lw.Translation)
                    .ThenInclude(translation => translation.Meanings)
                        .ThenInclude(meaning => meaning.Examples)
                .Include(lw => lw.Translation)
                    .ThenInclude(translation => translation.Meanings)
                        .ThenInclude(meaning => meaning.Synonyms)
                .AsSplitQuery()
                .Where(lw => lw.UserId == userId)
                .ToListAsync(token);
        }

    }
}
