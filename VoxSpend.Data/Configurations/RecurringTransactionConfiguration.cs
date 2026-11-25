using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Configurations;

/// <summary>
/// Entity Framework configuration for RecurringTransaction entity
/// </summary>
public class RecurringTransactionConfiguration : IEntityTypeConfiguration<RecurringTransaction>
{
    public void Configure(EntityTypeBuilder<RecurringTransaction> builder)
    {
        // Primary key
        builder.HasKey(rt => rt.Id);

        // Properties configurations
        builder.Property(rt => rt.UserId)
            .IsRequired();

        builder.Property(rt => rt.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(rt => rt.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(rt => rt.Amount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(rt => rt.Currency)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(3);

        builder.Property(rt => rt.Type)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(rt => rt.Pattern)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(rt => rt.RecurrenceInterval)
            .HasDefaultValue(1);

        builder.Property(rt => rt.StartDate)
            .IsRequired();

        builder.Property(rt => rt.TimeZoneId)
            .IsRequired()
            .HasMaxLength(64)
            .HasDefaultValue("UTC");

        builder.Property(rt => rt.RequiresApproval)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(rt => rt.DaysBeforeNotification)
            .HasDefaultValue(3);

        builder.Property(rt => rt.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasDefaultValue(RecurringTransactionStatus.Active);

        builder.Property(rt => rt.ExecutionCount)
            .HasDefaultValue(0);

        builder.Property(rt => rt.Notes)
            .HasMaxLength(1000);

        builder.Property(rt => rt.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(rt => rt.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        // Relationships
        builder.HasOne(rt => rt.Category)
            .WithMany()
            .HasForeignKey(rt => rt.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(rt => rt.Account)
            .WithMany()
            .HasForeignKey(rt => rt.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(rt => rt.Executions)
            .WithOne(e => e.RecurringTransaction)
            .HasForeignKey(e => e.RecurringTransactionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes for performance
        builder.HasIndex(rt => rt.UserId);
        builder.HasIndex(rt => rt.Status);
        builder.HasIndex(rt => rt.NextExecutionDate);
        builder.HasIndex(rt => new { rt.UserId, rt.Status });
        builder.HasIndex(rt => new { rt.Status, rt.NextExecutionDate });
        builder.HasIndex(rt => new { rt.UserId, rt.Status, rt.NextExecutionDate });
    }
}