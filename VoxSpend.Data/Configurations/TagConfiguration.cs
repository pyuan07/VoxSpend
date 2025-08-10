using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    /// <summary>
    /// Configuration for Tag entity
    /// </summary>
    public class TagConfiguration : IEntityTypeConfiguration<Tag>
    {
        public void Configure(EntityTypeBuilder<Tag> builder)
        {
            // Primary key
            builder.HasKey(t => t.Id);

            // Properties
            builder.Property(t => t.Name)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(t => t.Description)
                .HasMaxLength(200);

            builder.Property(t => t.Color)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("#6B7280");

            builder.Property(t => t.UserId)
                .IsRequired();

            // Timestamps
            builder.Property(t => t.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            builder.Property(t => t.UpdatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            // Relationships
            builder.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes
            builder.HasIndex(t => new { t.UserId, t.Name })
                .IsUnique();

            builder.HasIndex(t => t.UserId);
        }
    }

    /// <summary>
    /// Configuration for TransactionTag junction entity
    /// </summary>
    public class TransactionTagConfiguration : IEntityTypeConfiguration<TransactionTag>
    {
        public void Configure(EntityTypeBuilder<TransactionTag> builder)
        {
            // Primary key
            builder.HasKey(tt => tt.Id);

            // Properties
            builder.Property(tt => tt.TransactionId)
                .IsRequired();

            builder.Property(tt => tt.TagId)
                .IsRequired();

            builder.Property(tt => tt.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            // Relationships
            builder.HasOne(tt => tt.Transaction)
                .WithMany(t => t.TransactionTags)
                .HasForeignKey(tt => tt.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(tt => tt.Tag)
                .WithMany(t => t.TransactionTags)
                .HasForeignKey(tt => tt.TagId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes
            builder.HasIndex(tt => new { tt.TransactionId, tt.TagId })
                .IsUnique();

            builder.HasIndex(tt => tt.TransactionId);
            builder.HasIndex(tt => tt.TagId);
        }
    }
}