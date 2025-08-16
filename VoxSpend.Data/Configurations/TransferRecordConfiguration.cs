using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    /// <summary>
    /// Entity Framework configuration for TransferRecord entity
    /// </summary>
    public class TransferRecordConfiguration : IEntityTypeConfiguration<TransferRecord>
    {
        public void Configure(EntityTypeBuilder<TransferRecord> builder)
        {
            builder.ToTable("TransferRecords");

            builder.HasKey(t => t.Id);

            builder.Property(t => t.UserId)
                .IsRequired();

            builder.Property(t => t.FromAmount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(t => t.FromCurrency)
                .IsRequired()
                .HasMaxLength(3);

            builder.Property(t => t.ToAmount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            builder.Property(t => t.ToCurrency)
                .IsRequired()
                .HasMaxLength(3);

            builder.Property(t => t.ExchangeRate)
                .HasColumnType("decimal(18,8)")
                .IsRequired(false);

            builder.Property(t => t.TransferType)
                .HasMaxLength(50)
                .HasDefaultValue("Manual");

            builder.Property(t => t.Description)
                .HasMaxLength(500);

            builder.Property(t => t.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            // Foreign key relationships
            builder.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(t => t.FromAccount)
                .WithMany()
                .HasForeignKey(t => t.FromAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.ToAccount)
                .WithMany()
                .HasForeignKey(t => t.ToAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes for performance
            builder.HasIndex(t => t.UserId)
                .HasDatabaseName("IX_TransferRecords_UserId");

            builder.HasIndex(t => new { t.UserId, t.CreatedAt })
                .HasDatabaseName("IX_TransferRecords_UserId_CreatedAt");

            builder.HasIndex(t => t.FromAccountId)
                .HasDatabaseName("IX_TransferRecords_FromAccountId");

            builder.HasIndex(t => t.ToAccountId)
                .HasDatabaseName("IX_TransferRecords_ToAccountId");

            builder.HasIndex(t => t.TransferType)
                .HasDatabaseName("IX_TransferRecords_TransferType");
        }
    }
}