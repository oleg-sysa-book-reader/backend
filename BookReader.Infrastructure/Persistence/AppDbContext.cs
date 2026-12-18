using BookReader.Core.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookReader.Infrastructure.Persistence
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }

        public DbSet<Book> Books => Set<Book>();
        public DbSet<Translation> Translations => Set<Translation>();
        public DbSet<User> Users => Set<User>();
        public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
        public DbSet<LearningWord> LearningWords => Set<LearningWord>();
        public DbSet<WordMeaning> WordMeanings => Set<WordMeaning>();
        public DbSet<WordExample> WordExamples => Set<WordExample>();
        public DbSet<WordSynonym> WordSynonyms => Set<WordSynonym>();
    }
}
