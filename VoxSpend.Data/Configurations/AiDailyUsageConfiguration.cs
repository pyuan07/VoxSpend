using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Configurations
{
    public class AiDailyUsageConfiguration : IEntityTypeConfiguration<AiDailyUsage>
    {
        public void Configure(EntityTypeBuilder<AiDailyUsage> builder)
        {
            builder.ToTable("AiDailyUsages");

            // One row per user per day: the key the atomic upsert in AiDailyUsageRepository conflicts on
            builder.HasKey(u => new { u.UserId, u.UsageDate });

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(u => u.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
