using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    /// <summary>
    /// Entity Framework configuration for RefreshToken entity
    /// </summary>
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        // Hex-encoded SHA-256 is 64 characters.
        private const int TokenHashLength = 64;

        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.ToTable("RefreshTokens");

            builder.HasKey(t => t.Id);

            builder.Property(t => t.TokenHash)
                .IsRequired()
                .HasMaxLength(TokenHashLength);

            builder.Property(t => t.ReplacedByTokenHash)
                .HasMaxLength(TokenHashLength);

            builder.Property(t => t.CreatedAt).IsRequired();
            builder.Property(t => t.ExpiresAt).IsRequired();

            // Rotation and revocation update RevokedAt only where it is still null,
            // so concurrent refreshes with the same token cannot both succeed.
            builder.Property(t => t.RevokedAt).IsConcurrencyToken();

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(t => t.TokenHash)
                .IsUnique()
                .HasDatabaseName("IX_RefreshTokens_TokenHash");

            // Revoke-all and expired-token cleanup per user
            builder.HasIndex(t => new { t.UserId, t.ExpiresAt })
                .HasDatabaseName("IX_RefreshTokens_UserId_ExpiresAt");
        }
    }
}
