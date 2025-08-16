using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");

        // Primary Key
        builder.HasKey(a => a.Id);

        // Properties
        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Description)
            .HasMaxLength(200);

        builder.Property(a => a.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(a => a.Balance)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(a => a.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .HasConversion<string>();

        builder.Property(a => a.Icon)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("wallet");

        builder.Property(a => a.Color)
            .IsRequired()
            .HasMaxLength(7)
            .HasDefaultValue("#6366f1");

        builder.Property(a => a.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(a => a.IsDefault)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        builder.Property(a => a.UpdatedAt)
            .IsRequired();

        // Relationships
        builder.HasOne(a => a.User)
            .WithMany(u => u.Accounts)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Transactions)
            .WithOne(t => t.Account)
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(a => a.UserId)
            .HasDatabaseName("IX_Accounts_UserId");

        builder.HasIndex(a => new { a.UserId, a.IsDefault })
            .HasDatabaseName("IX_Accounts_UserId_IsDefault");

        builder.HasIndex(a => new { a.UserId, a.IsActive })
            .HasDatabaseName("IX_Accounts_UserId_IsActive");
    }
}