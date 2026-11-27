using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Moq;
using VoxSpend.Data;

namespace VoxSpend.Tests.Integration;

/// <summary>
/// Migration AddUserExternalLogins moves each user's OAuth identity from Users.ExternalId/ExternalProvider into
/// the UserExternalLogins table and drops the old columns. If the copy failed, every OAuth user would silently lose
/// their link, so it is checked against real PostgreSQL in both directions.
///
/// Skipped unless VOXSPEND_TEST_POSTGRES is set (see <see cref="PostgresMoneyTests"/>). Wipes that database.
/// </summary>
[TestFixture, Category("Postgres"), NonParallelizable]
public class PostgresExternalLoginMigrationTests
{
    private const string Before = "20261125132603_AddRefreshTokenRevocation";
    private const string Target = "20261126141346_AddUserExternalLogins";

    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("VOXSPEND_TEST_POSTGRES");

    private static AppDbContext NewContext() => new(
        new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options,
        new Mock<IHttpContextAccessor>().Object);

    [SetUp]
    public void RequirePostgres()
    {
        if (string.IsNullOrEmpty(ConnectionString))
            Assert.Ignore("VOXSPEND_TEST_POSTGRES is not set");
    }

    [Test]
    public void Up_CopiesLegacyLinks_AndDown_RestoresThem()
    {
        var googleUser = Guid.NewGuid();
        var passwordUser = Guid.NewGuid();

        using (var db = NewContext())
        {
            db.Database.EnsureDeleted();
            db.GetService<IMigrator>().Migrate(Before);
            db.Database.ExecuteSqlRaw(
                """
                INSERT INTO "Users" ("Id", "Email", "Username", "PasswordHash", "IsEmailVerified", "DefaultCurrency", "DefaultLanguage", "CreatedAt", "ExternalId", "ExternalProvider")
                VALUES ({0}, 'g@example.com', 'g', '!x', TRUE, 'USD', 'en', NOW(), 'google-123', 'Google'),
                       ({1}, 'p@example.com', 'p', 'PBKDF2:1:a:b', TRUE, 'USD', 'en', NOW(), NULL, NULL);
                """,
                googleUser, passwordUser);

            db.GetService<IMigrator>().Migrate(Target);
        }

        using (var db = NewContext())
        {
            db.UserExternalLogins.AsNoTracking().ToList().Should().ContainSingle()
                .Which.Should().Match<VoxSpend.Data.Entities.UserExternalLogin>(l =>
                    l.UserId == googleUser && l.Provider == "Google" && l.ProviderUserId == "google-123");

            db.GetService<IMigrator>().Migrate(Before);

            var restored = db.Database
                .SqlQueryRaw<string>("""SELECT "ExternalId" AS "Value" FROM "Users" WHERE "Id" = {0}""", googleUser)
                .ToList();
            restored.Should().Equal("google-123");
        }
    }
}
