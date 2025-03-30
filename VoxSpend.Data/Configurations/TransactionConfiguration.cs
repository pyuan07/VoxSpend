using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    /// <summary>
    /// Configuration class for Category entity
    /// </summary>
    public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
    {
        public void Configure(EntityTypeBuilder<Transaction> builder)
        {
            // Primary key
            builder.HasKey(t => t.Id);

            // Properties configurations
            builder.Property(t => t.Description)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(t => t.Amount)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(t => t.Currency)
                .IsRequired()
                .HasConversion<string>()
                .HasMaxLength(3);

            builder.Property(t => t.TransactionDate)
                .IsRequired();

            builder.Property(t => t.Notes)
                .HasMaxLength(500);

            builder.Property(t => t.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("DATETIME('now', 'utc')");

            builder.Property(t => t.UpdatedAt)
                .IsRequired()
                .HasDefaultValueSql("DATETIME('now', 'utc')");

            // Relationships
            builder.HasOne(t => t.Category)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            builder.HasIndex(t => t.UserId);
            builder.HasIndex(t => t.TransactionDate);
            builder.HasIndex(t => t.CategoryId);
        }
    }
} 