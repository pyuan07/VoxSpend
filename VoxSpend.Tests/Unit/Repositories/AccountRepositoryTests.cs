using FluentAssertions;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Repositories;

[TestFixture]
public class AccountRepositoryTests : TestBase
{
    [Test]
    public async Task GetAccountStatsAsync_ComputesAggregatesWithoutLoadingTransactions()
    {
        await using var db = CreateInMemoryDbContext();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var account = new Account
        {
            UserId = userId,
            Name = "Main Wallet",
            Type = AccountType.Cash,
            Currency = CurrencyCode.USD,
            Balance = 500m,
            IsActive = true
        };
        var emptyAccount = new Account
        {
            UserId = userId,
            Name = "Savings",
            Type = AccountType.Savings,
            Currency = CurrencyCode.USD,
            Balance = 100m,
            IsActive = true
        };
        db.Accounts.AddRange(account, emptyAccount);
        await db.SaveChangesAsync();

        var firstDate = new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        var lastDate = new DateTimeOffset(2026, 2, 18, 14, 30, 0, TimeSpan.Zero);
        db.Transactions.AddRange(
            new Transaction { UserId = userId, AccountId = account.Id, Amount = 120m, Type = TransactionType.Income, Currency = CurrencyCode.USD, TransactionDate = firstDate, Description = "Salary" },
            new Transaction { UserId = userId, AccountId = account.Id, Amount = 45.5m, Type = TransactionType.Expense, Currency = CurrencyCode.USD, TransactionDate = lastDate, Description = "Dinner" },
            new Transaction { UserId = otherUserId, AccountId = account.Id, Amount = 999m, Type = TransactionType.Income, Currency = CurrencyCode.USD, TransactionDate = lastDate.AddDays(1), Description = "Other user" });
        await db.SaveChangesAsync();

        var repo = new AccountRepository(db);

        var stats = await repo.GetAccountStatsAsync(userId, account.Id);
        stats.Should().NotBeNull();
        stats!.TransactionCount.Should().Be(2);
        stats.TotalIncome.Should().Be(120m);
        stats.TotalExpenses.Should().Be(45.5m);
        stats.LastTransactionDate.Should().Be(lastDate);

        var emptyStats = await repo.GetAccountStatsAsync(userId, emptyAccount.Id);
        emptyStats.Should().NotBeNull();
        emptyStats!.TransactionCount.Should().Be(0);
        emptyStats.TotalIncome.Should().Be(0m);
        emptyStats.TotalExpenses.Should().Be(0m);
        emptyStats.LastTransactionDate.Should().BeNull();

        (await repo.GetAccountStatsAsync(otherUserId, account.Id)).Should().BeNull();
    }
}
