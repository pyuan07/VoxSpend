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

            // Voice processing fields
            builder.Property(t => t.OriginalVoiceText)
                .HasMaxLength(2000);

            builder.Property(t => t.ProcessedText)
                .HasMaxLength(2000);

            builder.Property(t => t.ConfidenceScore)
                .HasColumnType("decimal(5,2)");

            builder.Property(t => t.VoiceProvider)
                .HasMaxLength(50);

            builder.Property(t => t.ProcessingErrors)
                .HasMaxLength(1000);

            builder.Property(t => t.IsVoiceGenerated)
                .HasDefaultValue(false);

            // Enhanced transaction fields
            builder.Property(t => t.MerchantName)
                .HasMaxLength(200);

            builder.Property(t => t.TaxAmount)
                .HasColumnType("decimal(18,2)");

            builder.Property(t => t.Location)
                .HasMaxLength(200);

            builder.Property(t => t.Tags)
                .HasMaxLength(1000);

            // Receipt processing fields
            builder.Property(t => t.ReceiptImageUrl)
                .HasMaxLength(500);

            builder.Property(t => t.ReceiptOcrText)
                .HasMaxLength(2000);

            builder.Property(t => t.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            builder.Property(t => t.UpdatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            // Relationships
            builder.HasOne(t => t.Category)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.ParentTransaction)
                .WithMany(t => t.ChildTransactions)
                .HasForeignKey(t => t.ParentTransactionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            builder.HasIndex(t => t.UserId);
            builder.HasIndex(t => t.TransactionDate);
            builder.HasIndex(t => t.CategoryId);
            builder.HasIndex(t => t.MerchantName);
            builder.HasIndex(t => t.IsVoiceGenerated);
            builder.HasIndex(t => t.ParentTransactionId);
            builder.HasIndex(t => new { t.UserId, t.TransactionDate });
            builder.HasIndex(t => new { t.UserId, t.CategoryId, t.TransactionDate });
        }
    }
} 