using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    /// <summary>
    /// Entity Framework configuration for ExchangeRate entity
    /// </summary>
    public class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
    {
        public void Configure(EntityTypeBuilder<ExchangeRate> builder)
        {
            builder.ToTable("ExchangeRates");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.FromCurrency)
                .IsRequired()
                .HasMaxLength(3);

            builder.Property(e => e.ToCurrency)
                .IsRequired()
                .HasMaxLength(3);

            builder.Property(e => e.Rate)
                .HasColumnType("decimal(18,8)")
                .IsRequired();

            builder.Property(e => e.Source)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(e => e.IsActive)
                .HasDefaultValue(true);

            builder.Property(e => e.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            builder.Property(e => e.UpdatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            // Indexes for performance
            builder.HasIndex(e => new { e.FromCurrency, e.ToCurrency, e.IsActive })
                .HasDatabaseName("IX_ExchangeRates_FromCurrency_ToCurrency_IsActive");

            builder.HasIndex(e => e.FetchedAt)
                .HasDatabaseName("IX_ExchangeRates_FetchedAt");

            builder.HasIndex(e => new { e.IsActive, e.FetchedAt })
                .HasDatabaseName("IX_ExchangeRates_IsActive_FetchedAt");
        }
    }
}