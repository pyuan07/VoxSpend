using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace VoxSpend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountSupportWithDataMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Step 1: Create the Accounts table first
            migrationBuilder.CreateTable(
                name: "Accounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Balance = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    InstitutionName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "wallet"),
                    Color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false, defaultValue: "#6366f1"),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreditLimit = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    InterestRate = table.Column<decimal>(type: "numeric(5,4)", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Accounts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Step 2: Create indexes for the Accounts table
            migrationBuilder.CreateIndex(
                name: "IX_Accounts_UserId",
                table: "Accounts",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_UserId_IsActive",
                table: "Accounts",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_UserId_IsDefault",
                table: "Accounts",
                columns: new[] { "UserId", "IsDefault" });

            // Step 3: Create default accounts for existing users
            migrationBuilder.Sql(@"
                INSERT INTO ""Accounts"" (""UserId"", ""Name"", ""Type"", ""Balance"", ""Currency"", ""IsDefault"", ""IsActive"", ""CreatedAt"", ""UpdatedAt"")
                SELECT 
                    ""Id"" as ""UserId"",
                    'Default Account' as ""Name"",
                    0 as ""Type"",
                    0.00 as ""Balance"",
                    'USD' as ""Currency"",
                    true as ""IsDefault"",
                    true as ""IsActive"",
                    NOW() as ""CreatedAt"",
                    NOW() as ""UpdatedAt""
                FROM ""Users""
                WHERE NOT EXISTS (
                    SELECT 1 FROM ""Accounts"" WHERE ""Accounts"".""UserId"" = ""Users"".""Id""
                );
            ");

            // Step 4: Add AccountId column to Transactions (nullable initially)
            migrationBuilder.AddColumn<int>(
                name: "AccountId",
                table: "Transactions",
                type: "integer",
                nullable: true);

            // Step 5: Update existing transactions to reference default accounts
            migrationBuilder.Sql(@"
                UPDATE ""Transactions"" 
                SET ""AccountId"" = (
                    SELECT ""Id"" 
                    FROM ""Accounts"" 
                    WHERE ""Accounts"".""UserId"" = ""Transactions"".""UserId"" 
                    AND ""Accounts"".""IsDefault"" = true 
                    LIMIT 1
                )
                WHERE ""AccountId"" IS NULL;
            ");

            // Step 6: Make AccountId NOT NULL now that all transactions have valid AccountIds
            migrationBuilder.AlterColumn<int>(
                name: "AccountId",
                table: "Transactions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            // Step 7: Create index for Transactions.AccountId
            migrationBuilder.CreateIndex(
                name: "IX_Transactions_AccountId",
                table: "Transactions",
                column: "AccountId");

            // Step 8: Add the foreign key constraint
            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Accounts_AccountId",
                table: "Transactions",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Accounts_AccountId",
                table: "Transactions");

            migrationBuilder.DropTable(
                name: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_AccountId",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Transactions");
        }
    }
}
