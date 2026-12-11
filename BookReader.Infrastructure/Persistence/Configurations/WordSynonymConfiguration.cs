using BookReader.Core.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookReader.Infrastructure.Persistence.Configurations
{
    public class WordSynonymConfiguration : IEntityTypeConfiguration<WordSynonym>
    {
        public void Configure(EntityTypeBuilder<WordSynonym> builder)
        {
            builder.ToTable("word_synonyms");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .ValueGeneratedOnAdd();

            builder.Property(x => x.Source)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(x => x.SynonymTranslation)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(x => x.WordMeaningId)
                .IsRequired();
            builder.HasOne(x => x.Meaning)
                .WithMany(x => x.Synonyms)
                .HasForeignKey(x => x.WordMeaningId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => x.WordMeaningId);
        }
    }
}
