using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VoxSpend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingTransactionIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add index for UserId + CategoryId (filter by category) if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_class c
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE c.relname = 'IX_Transactions_UserId_CategoryId'
                        AND n.nspname = 'public'
                    ) THEN
                        CREATE INDEX ""IX_Transactions_UserId_CategoryId"" ON ""Transactions"" (""UserId"", ""CategoryId"");
                    END IF;
                END $$;
            ");

            // Add index for UserId + Type (filter by transaction type) if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_class c
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE c.relname = 'IX_Transactions_UserId_Type'
                        AND n.nspname = 'public'
                    ) THEN
                        CREATE INDEX ""IX_Transactions_UserId_Type"" ON ""Transactions"" (""UserId"", ""Type"");
                    END IF;
                END $$;
            ");

            // Add index for UserId + AccountId (filter by account) if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_class c
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE c.relname = 'IX_Transactions_UserId_AccountId'
                        AND n.nspname = 'public'
                    ) THEN
                        CREATE INDEX ""IX_Transactions_UserId_AccountId"" ON ""Transactions"" (""UserId"", ""AccountId"");
                    END IF;
                END $$;
            ");

            // Add index for TransferPairId (for transfer queries) if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_class c
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE c.relname = 'IX_Transactions_TransferPairId'
                        AND n.nspname = 'public'
                    ) THEN
                        CREATE INDEX ""IX_Transactions_TransferPairId"" ON ""Transactions"" (""TransferPairId"") WHERE ""TransferPairId"" IS NOT NULL;
                    END IF;
                END $$;
            ");

            // Add composite index for dashboard analytics queries if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_class c
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE c.relname = 'IX_Transactions_UserId_TransactionDate_Type'
                        AND n.nspname = 'public'
                    ) THEN
                        CREATE INDEX ""IX_Transactions_UserId_TransactionDate_Type"" ON ""Transactions"" (""UserId"", ""TransactionDate"", ""Type"");
                    END IF;
                END $$;
            ");

            // Add index for CreatedAt for sorting recent transactions if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_class c
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE c.relname = 'IX_Transactions_CreatedAt'
                        AND n.nspname = 'public'
                    ) THEN
                        CREATE INDEX ""IX_Transactions_CreatedAt"" ON ""Transactions"" (""CreatedAt"");
                    END IF;
                END $$;
            ");

            // Add index for Amount for range queries if it doesn't exist
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_class c
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE c.relname = 'IX_Transactions_Amount'
                        AND n.nspname = 'public'
                    ) THEN
                        CREATE INDEX ""IX_Transactions_Amount"" ON ""Transactions"" (""Amount"");
                    END IF;
                END $$;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop indexes if they exist
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_Transactions_UserId_CategoryId"";");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_Transactions_UserId_Type"";");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_Transactions_UserId_AccountId"";");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_Transactions_TransferPairId"";");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_Transactions_UserId_TransactionDate_Type"";");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_Transactions_CreatedAt"";");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_Transactions_Amount"";");
        }
    }
}