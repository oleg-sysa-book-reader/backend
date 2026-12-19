using BookReader.Core.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookReader.Infrastructure.Persistence.Configurations
{
    public class WordMeaningConfiguration : IEntityTypeConfiguration<WordMeaning>
    {

        public void Configure(EntityTypeBuilder<WordMeaning> builder)
        {
            builder.ToTable("word_meanings");

            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id)
                .ValueGeneratedOnAdd();

            builder.Property(x => x.TranslationId)
                .IsRequired();

            builder.Property(x => x.WordTranslation)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(x => x.PartOfSpeech)
                .IsRequired();

            builder.HasIndex(x => x.TranslationId);

            builder.HasOne(x => x.Translation)
                .WithMany(x => x.Meanings)
                .HasForeignKey(x => x.TranslationId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
