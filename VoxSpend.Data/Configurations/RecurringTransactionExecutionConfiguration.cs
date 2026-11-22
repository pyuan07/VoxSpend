using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Configurations;

/// <summary>
/// Entity Framework configuration for RecurringTransactionExecution entity
/// </summary>
public class RecurringTransactionExecutionConfiguration : IEntityTypeConfiguration<RecurringTransactionExecution>
{
    public void Configure(EntityTypeBuilder<RecurringTransactionExecution> builder)
    {
        // Primary key
        builder.HasKey(e => e.Id);

        // Properties configurations
        builder.Property(e => e.RecurringTransactionId)
            .IsRequired();

        builder.Property(e => e.ScheduledDate)
            .IsRequired();

        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasDefaultValue(ExecutionStatus.Pending);

        builder.Property(e => e.ExecutedAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(e => e.Notes)
            .HasMaxLength(500);

        builder.Property(e => e.StatusReason)
            .HasMaxLength(500);

        builder.Property(e => e.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(e => e.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        // Relationships
        builder.HasOne(e => e.RecurringTransaction)
            .WithMany(rt => rt.Executions)
            .HasForeignKey(e => e.RecurringTransactionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Transaction)
            .WithMany()
            .HasForeignKey(e => e.TransactionId)
            .OnDelete(DeleteBehavior.SetNull);

        // Indexes for performance
        builder.HasIndex(e => e.RecurringTransactionId);
        builder.HasIndex(e => e.ScheduledDate);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ExecutedDate);
        builder.HasIndex(e => new { e.RecurringTransactionId, e.Status });
        builder.HasIndex(e => new { e.Status, e.ScheduledDate });
        // One execution per occurrence: the generator relies on this to stay idempotent
        // across restarts and when several API instances run it at the same time.
        builder.HasIndex(e => new { e.RecurringTransactionId, e.ScheduledDate })
            .IsUnique();
    }
}