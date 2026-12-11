using BookReader.Core.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookReader.Infrastructure.Persistence.Configurations
{
    public class WordExampleConfiguration : IEntityTypeConfiguration<WordExample>
    {
        public void Configure(EntityTypeBuilder<WordExample> builder)
        {
            builder.ToTable("word_examples");

            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id)
                .ValueGeneratedOnAdd();

            builder.Property(x => x.Sentence)
                .HasMaxLength(300)
                .IsRequired();

            builder.Property(x => x.TranslationValue)
                .HasMaxLength(300)
                .IsRequired();

            builder.Property(x => x.WordMeaningId)
                .IsRequired();

            builder.HasIndex(x => x.WordMeaningId);
            builder.HasOne(x => x.Meaning)
               .WithMany(x => x.Examples)
               .HasForeignKey(x => x.WordMeaningId)
               .IsRequired()
               .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
