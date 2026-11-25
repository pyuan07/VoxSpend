using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VoxSpend.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecurringTransactionsTimeZoneAndUniqueOccurrence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RecurringTransactionExecutions_RecurringTransactionId_Sched~",
                table: "RecurringTransactionExecutions");

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "RecurringTransactions",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "UTC");

            // The old generator could write two executions for the same occurrence. Keep the one that
            // produced a transaction (or the oldest) so the unique index below can be created.
            migrationBuilder.Sql("""
                DELETE FROM "RecurringTransactionExecutions" e
                USING (
                    SELECT "Id",
                           ROW_NUMBER() OVER (
                               PARTITION BY "RecurringTransactionId", "ScheduledDate"
                               ORDER BY ("TransactionId" IS NULL), "Id") AS rn
                    FROM "RecurringTransactionExecutions"
                ) d
                WHERE e."Id" = d."Id" AND d.rn > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactionExecutions_RecurringTransactionId_Sched~",
                table: "RecurringTransactionExecutions",
                columns: new[] { "RecurringTransactionId", "ScheduledDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RecurringTransactionExecutions_RecurringTransactionId_Sched~",
                table: "RecurringTransactionExecutions");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "RecurringTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactionExecutions_RecurringTransactionId_Sched~",
                table: "RecurringTransactionExecutions",
                columns: new[] { "RecurringTransactionId", "ScheduledDate" });
        }
    }
}
