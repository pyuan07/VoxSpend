using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VoxSpend.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Username = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    IsEmailVerified = table.Column<bool>(type: "INTEGER", nullable: false),
                    DefaultCurrency = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    LastLogin = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false, defaultValueSql: "DATETIME('now', 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Icon = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Color = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    IsSystem = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Categories_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Transactions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    TransactionDate = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false, defaultValueSql: "DATETIME('now', 'utc')"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false, defaultValueSql: "DATETIME('now', 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Transactions_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transactions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Color", "Description", "Icon", "IsSystem", "Name", "Type", "UserId" },
                values: new object[,]
                {
                    { 1, "#FF5733", "Restaurants, groceries, and food delivery", "restaurant", true, "Food & Dining", 0, null },
                    { 2, "#33A8FF", "Car expenses, public transit, and ride sharing", "directions_car", true, "Transportation", 0, null },
                    { 3, "#33FF57", "Rent, mortgage, and home maintenance", "home", true, "Housing", 0, null },
                    { 4, "#D133FF", "Movies, events, and leisure activities", "movie", true, "Entertainment", 0, null },
                    { 5, "#FF33E9", "Video games and gaming equipment", "sports_esports", true, "Gaming", 0, null },
                    { 6, "#33FFE3", "Clothing, electronics, and personal items", "shopping_cart", true, "Shopping", 0, null },
                    { 7, "#FFD133", "Electricity, water, internet, and phone bills", "power", true, "Utilities", 0, null },
                    { 8, "#FF3352", "Medical expenses, insurance, and fitness", "local_hospital", true, "Health", 0, null },
                    { 9, "#3352FF", "Vacations, flights, and hotels", "flight", true, "Travel", 0, null },
                    { 10, "#52FF33", "Tuition, books, and courses", "school", true, "Education", 0, null },
                    { 11, "#FF9933", "Presents, charity, and donations", "card_giftcard", true, "Gifts & Donations", 0, null },
                    { 12, "#FF33A8", "Haircuts, cosmetics, and self-care items", "spa", true, "Personal Care", 0, null },
                    { 13, "#BBBBBB", "Miscellaneous expenses", "more_horiz", true, "Other Expenses", 0, null },
                    { 14, "#4CAF50", "Regular employment income", "work", true, "Salary", 1, null },
                    { 15, "#009688", "Contract work and freelance projects", "computer", true, "Freelance", 1, null },
                    { 16, "#9C27B0", "Dividends, interest, and capital gains", "trending_up", true, "Investments", 1, null },
                    { 17, "#E91E63", "Money received as gifts", "redeem", true, "Gifts", 1, null },
                    { 18, "#03A9F4", "Returns and reimbursements", "assignment_return", true, "Refunds", 1, null },
                    { 19, "#FFC107", "Work bonuses and incentives", "star", true, "Bonus", 1, null },
                    { 20, "#795548", "Income from property rentals", "apartment", true, "Rental Income", 1, null },
                    { 21, "#607D8B", "Miscellaneous income sources", "attach_money", true, "Other Income", 1, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name_UserId",
                table: "Categories",
                columns: new[] { "Name", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categories_UserId",
                table: "Categories",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_CategoryId",
                table: "Transactions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_TransactionDate",
                table: "Transactions",
                column: "TransactionDate");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId",
                table: "Transactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Transactions");

            migrationBuilder.DropTable(
                name: "Categories");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
