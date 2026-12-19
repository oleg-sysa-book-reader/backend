using BookReader.Core.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookReader.Infrastructure.Persistence.Configurations
{
    public class UserPreferencesConfiguration : IEntityTypeConfiguration<UserPreferences>
    {
        public void Configure(EntityTypeBuilder<UserPreferences> builder)
        {
            builder.HasKey(x => x.UserId);

            builder.Property(x => x.PrimaryLanguage)
                .HasMaxLength(10)
                .IsRequired();

            builder.Property(x => x.LearningLanguage)
                .HasMaxLength(10)
                .IsRequired();

            builder.HasOne(x => x.User)
                .WithOne(x => x.Preferences)
                .HasForeignKey<UserPreferences>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.ToTable("user_preferences", t =>
                t.HasCheckConstraint(
                    "CK_UserPreferences_DifferentLanguages",
                    "\"PrimaryLanguage\" <> \"LearningLanguage\""));
        }
    }
}
