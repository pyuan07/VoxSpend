using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    public class UserAiCredentialConfiguration : IEntityTypeConfiguration<UserAiCredential>
    {
        public void Configure(EntityTypeBuilder<UserAiCredential> builder)
        {
            builder.ToTable("UserAiCredentials");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.Provider).IsRequired().HasMaxLength(20);
            builder.Property(c => c.EncryptedApiKey).IsRequired();
            builder.Property(c => c.KeyHint).IsRequired().HasMaxLength(8);
            builder.Property(c => c.ModelName).HasMaxLength(128);
            builder.Property(c => c.CreatedAt).IsRequired().HasDefaultValueSql("NOW()");
            builder.Property(c => c.UpdatedAt).IsRequired().HasDefaultValueSql("NOW()");

            builder.HasOne(c => c.User)
                .WithMany(u => u.AiCredentials)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // One key per provider per user
            builder.HasIndex(c => new { c.UserId, c.Provider })
                .IsUnique()
                .HasDatabaseName("IX_UserAiCredentials_UserId_Provider");
        }
    }
}
