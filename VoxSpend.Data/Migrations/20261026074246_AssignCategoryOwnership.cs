using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VoxSpend.Data.Migrations
{
    /// <summary>
    /// Data migration. Before categories were user-scoped, the create endpoint never set UserId, so every
    /// user-created category was stored as (UserId NULL, IsSystem false): visible to everyone and, under
    /// the new rules, editable by no one. This assigns each such category to the users who actually use it:
    ///   - "Transfer" (auto-created by the old TransferService) becomes the shared system category
    ///   - used by one user            -> owned by that user
    ///   - used by several users       -> heaviest user keeps it; every other user gets their own copy
    ///                                    and their transactions/budgets/recurring rows are repointed
    ///   - user already has that name  -> merged into the user's existing category (unique Name+UserId)
    ///   - all users merged elsewhere  -> the now-unreferenced orphan row is deleted
    ///   - used by nobody              -> left as-is and reported (the creator cannot be determined)
    /// Idempotent: a second run finds no unowned non-system categories that are in use.
    /// </summary>
    public partial class AssignCategoryOwnership : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DO $$
DECLARE
    cat RECORD;
    usr RECORD;
    had_users boolean;
    original_assigned boolean;
    existing_id integer;
    target_id integer;
    left_unowned integer;
BEGIN
    -- 1. The old TransferService created a shared 'Transfer' category; it is now a system category.
    UPDATE ""Categories""
    SET ""IsSystem"" = true
    WHERE ""UserId"" IS NULL AND ""IsSystem"" = false AND lower(""Name"") = 'transfer';

    -- 2. Give every remaining unowned category to the users that reference it.
    FOR cat IN
        SELECT * FROM ""Categories"" WHERE ""UserId"" IS NULL AND ""IsSystem"" = false ORDER BY ""Id""
    LOOP
        had_users := false;
        original_assigned := false;

        FOR usr IN
            SELECT refs.""UserId"" AS user_id, count(*) AS uses
            FROM (
                SELECT ""UserId"" FROM ""Transactions"" WHERE ""CategoryId"" = cat.""Id""
                UNION ALL
                SELECT ""UserId"" FROM ""Budgets"" WHERE ""CategoryId"" = cat.""Id""
                UNION ALL
                SELECT ""UserId"" FROM ""RecurringTransactions"" WHERE ""CategoryId"" = cat.""Id""
            ) AS refs
            GROUP BY refs.""UserId""
            ORDER BY count(*) DESC, refs.""UserId""
        LOOP
            had_users := true;

            existing_id := NULL;
            SELECT ""Id"" INTO existing_id
            FROM ""Categories""
            WHERE ""UserId"" = usr.user_id AND ""Name"" = cat.""Name""
            LIMIT 1;

            IF existing_id IS NOT NULL THEN
                -- User already owns a category with this name: merge into it
                target_id := existing_id;
            ELSIF NOT original_assigned THEN
                UPDATE ""Categories"" SET ""UserId"" = usr.user_id WHERE ""Id"" = cat.""Id"";
                original_assigned := true;
                target_id := cat.""Id"";
            ELSE
                INSERT INTO ""Categories"" (""Name"", ""Description"", ""Icon"", ""Color"", ""Symbol"", ""Type"", ""IsSystem"", ""UserId"")
                VALUES (cat.""Name"", cat.""Description"", cat.""Icon"", cat.""Color"", cat.""Symbol"", cat.""Type"", false, usr.user_id)
                RETURNING ""Id"" INTO target_id;
            END IF;

            IF target_id <> cat.""Id"" THEN
                UPDATE ""Transactions"" SET ""CategoryId"" = target_id
                WHERE ""CategoryId"" = cat.""Id"" AND ""UserId"" = usr.user_id;
                UPDATE ""Budgets"" SET ""CategoryId"" = target_id
                WHERE ""CategoryId"" = cat.""Id"" AND ""UserId"" = usr.user_id;
                UPDATE ""RecurringTransactions"" SET ""CategoryId"" = target_id
                WHERE ""CategoryId"" = cat.""Id"" AND ""UserId"" = usr.user_id;
            END IF;
        END LOOP;

        -- Every user that referenced it was merged into their own category: the orphan is now unused
        IF had_users AND NOT original_assigned THEN
            DELETE FROM ""Categories"" WHERE ""Id"" = cat.""Id"";
        END IF;
    END LOOP;

    SELECT count(*) INTO left_unowned
    FROM ""Categories"" WHERE ""UserId"" IS NULL AND ""IsSystem"" = false;

    IF left_unowned > 0 THEN
        RAISE NOTICE 'AssignCategoryOwnership: % unused category(ies) have no owner and were left unchanged (visible to all users, editable by none).', left_unowned;
    END IF;
END $$;
");
        }

        /// <summary>
        /// Not reversible: original ownership was never recorded, and reverting would re-expose
        /// user categories to every user. Intentionally a no-op.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty: see the summary above. Rolling back the schema leaves ownership as assigned.
        }
    }
}
