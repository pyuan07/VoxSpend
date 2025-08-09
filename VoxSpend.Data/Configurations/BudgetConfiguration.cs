using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    /// <summary>
    /// Configuration class for Budget entity
    /// </summary>
    public class BudgetConfiguration : IEntityTypeConfiguration<Budget>
    {
        public void Configure(EntityTypeBuilder<Budget> builder)
        {
            // Primary key
            builder.HasKey(b => b.Id);

            // Properties configurations
            builder.Property(b => b.Amount)
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            builder.Property(b => b.Period)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(b => b.StartDate)
                .IsRequired();

            builder.Property(b => b.Notes)
                .HasMaxLength(500);

            builder.Property(b => b.IsActive)
                .HasDefaultValue(true);

            builder.Property(b => b.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            builder.Property(b => b.UpdatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            // Relationships
            builder.HasOne(b => b.User)
                .WithMany(u => u.Budgets)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(b => b.Category)
                .WithMany(c => c.Budgets)
                .HasForeignKey(b => b.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // Indexes
            builder.HasIndex(b => b.UserId);
            builder.HasIndex(b => new { b.UserId, b.CategoryId, b.StartDate });
            builder.HasIndex(b => b.IsActive);
        }
    }
}