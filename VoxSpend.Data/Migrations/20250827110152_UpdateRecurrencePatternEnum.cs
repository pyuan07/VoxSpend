using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VoxSpend.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateRecurrencePatternEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Update existing RecurrencePattern values to new enum values
            // Old: Custom=0, Monthly=1, Quarterly=3, SemiAnnually=6, Annually=12
            // New: Daily=1, Weekly=7, Monthly=30, Quarterly=90, Annually=365
            
            migrationBuilder.Sql(@"
                UPDATE ""RecurringTransactions"" 
                SET ""Pattern"" = CASE 
                    WHEN ""Pattern"" = 'Custom' THEN 1        -- Custom -> Daily (1 day)
                    WHEN ""Pattern"" = 'Monthly' THEN 30      -- Monthly -> Monthly (30 days)
                    WHEN ""Pattern"" = 'Quarterly' THEN 90    -- Quarterly -> Quarterly (90 days)
                    WHEN ""Pattern"" = 'SemiAnnually' THEN 365  -- SemiAnnually -> Annually (365 days)
                    WHEN ""Pattern"" = 'Annually' THEN 365    -- Annually -> Annually (365 days)
                    WHEN ""Pattern"" = '0' THEN 1             -- Legacy Custom (0) -> Daily
                    WHEN ""Pattern"" = '1' THEN 30            -- Legacy Monthly (1) -> Monthly
                    WHEN ""Pattern"" = '3' THEN 90            -- Legacy Quarterly (3) -> Quarterly
                    WHEN ""Pattern"" = '6' THEN 365           -- Legacy SemiAnnually (6) -> Annually
                    WHEN ""Pattern"" = '12' THEN 365          -- Legacy Annually (12) -> Annually
                    ELSE 30  -- Default to Monthly
                END;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rollback to old enum values
            migrationBuilder.Sql(@"
                UPDATE ""RecurringTransactions"" 
                SET ""Pattern"" = CASE 
                    WHEN ""Pattern""::int = 1 THEN 0     -- Daily -> Custom
                    WHEN ""Pattern""::int = 7 THEN 0     -- Weekly -> Custom
                    WHEN ""Pattern""::int = 30 THEN 1    -- Monthly -> Monthly
                    WHEN ""Pattern""::int = 90 THEN 3    -- Quarterly -> Quarterly
                    WHEN ""Pattern""::int = 365 THEN 12  -- Annually -> Annually
                    ELSE 1  -- Default to Monthly
                END;
            ");
        }
    }
}
