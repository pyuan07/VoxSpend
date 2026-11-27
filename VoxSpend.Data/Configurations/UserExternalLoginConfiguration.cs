using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    /// <summary>
    /// Entity Framework configuration for UserExternalLogin entity
    /// </summary>
    public class UserExternalLoginConfiguration : IEntityTypeConfiguration<UserExternalLogin>
    {
        public void Configure(EntityTypeBuilder<UserExternalLogin> builder)
        {
            builder.ToTable("UserExternalLogins");

            builder.HasKey(l => l.Id);

            builder.Property(l => l.Provider)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(l => l.ProviderUserId)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(l => l.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            builder.HasOne(l => l.User)
                .WithMany(u => u.ExternalLogins)
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // One provider identity maps to at most one VoxSpend account
            builder.HasIndex(l => new { l.Provider, l.ProviderUserId })
                .IsUnique()
                .HasDatabaseName("IX_UserExternalLogins_Provider_ProviderUserId");

            // One VoxSpend user links at most one identity per provider
            builder.HasIndex(l => new { l.UserId, l.Provider })
                .IsUnique()
                .HasDatabaseName("IX_UserExternalLogins_UserId_Provider");
        }
    }
}
