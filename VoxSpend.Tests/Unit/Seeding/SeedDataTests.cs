using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using VoxSpend.Data;

namespace VoxSpend.Tests.Unit.Seeding;

[TestFixture]
public class SeedDataTests
{
    [Test]
    public async Task SeedDemoDataAsync_StoresPositiveAmounts_LikeTheApi()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        await using var db = new AppDbContext(options, Mock.Of<IHttpContextAccessor>());

        await SeedData.SeedDemoDataAsync(db, "hash");

        // The transaction type gives the direction; a negative expense would turn the
        // dashboard's net income and category percentages upside down.
        db.Transactions.Should().NotBeEmpty();
        db.Transactions.Should().OnlyContain(t => t.Amount > 0);
        db.RecurringTransactions.Should().OnlyContain(r => r.Amount > 0);
    }
}
