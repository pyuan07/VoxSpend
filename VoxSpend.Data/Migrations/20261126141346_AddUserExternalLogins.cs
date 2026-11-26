using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VoxSpend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserExternalLogins : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserExternalLogins",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProviderUserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserExternalLogins", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserExternalLogins_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserExternalLogins_Provider_ProviderUserId",
                table: "UserExternalLogins",
                columns: new[] { "Provider", "ProviderUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserExternalLogins_UserId_Provider",
                table: "UserExternalLogins",
                columns: new[] { "UserId", "Provider" },
                unique: true);

            // Preserve existing external provider links before dropping the legacy columns
            migrationBuilder.Sql(@"
                INSERT INTO ""UserExternalLogins"" (""Id"", ""UserId"", ""Provider"", ""ProviderUserId"", ""CreatedAt"")
                SELECT gen_random_uuid(), ""Id"", ""ExternalProvider"", ""ExternalId"", NOW()
                FROM ""Users""
                WHERE ""ExternalId"" IS NOT NULL AND ""ExternalId"" <> ''
                  AND ""ExternalProvider"" IS NOT NULL AND ""ExternalProvider"" <> '';
            ");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ExternalProvider",
                table: "Users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "Users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalProvider",
                table: "Users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            // The old schema holds one identity per user: keep each user's earliest link
            migrationBuilder.Sql(@"
                UPDATE ""Users"" AS u
                SET ""ExternalId"" = l.""ProviderUserId"", ""ExternalProvider"" = l.""Provider""
                FROM (
                    SELECT DISTINCT ON (""UserId"") ""UserId"", ""Provider"", ""ProviderUserId""
                    FROM ""UserExternalLogins""
                    ORDER BY ""UserId"", ""CreatedAt"", ""Provider""
                ) AS l
                WHERE l.""UserId"" = u.""Id"";
            ");

            migrationBuilder.DropTable(
                name: "UserExternalLogins");
        }
    }
}
