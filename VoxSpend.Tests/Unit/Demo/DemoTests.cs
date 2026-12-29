using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services.Demo;
using VoxSpend.Core.Services.OAuth;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Tests.Unit.Demo;

[TestFixture]
public class DemoTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 9, 30, 0, TimeSpan.Zero);

    private Mock<IUserRepository> _users = null!;
    private Mock<IRepository<RecurringTransaction>> _recurring = null!;
    private Mock<IRefreshTokenService> _refresh = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserRepository>();
        _users.Setup(r => r.ExecuteInTransactionAsync(It.IsAny<Func<Task<bool>>>())).Returns((Func<Task<bool>> run) => run());
        _recurring = new Mock<IRepository<RecurringTransaction>>();
        _refresh = new Mock<IRefreshTokenService>();
        _refresh.Setup(r => r.IssueAsync(It.IsAny<Guid>())).ReturnsAsync("refresh");
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private DemoService Service(bool enabled = true, int max = 2)
    {
        var tokens = new Mock<ITokenService>();
        tokens.Setup(t => t.GenerateJwtToken(It.IsAny<User>())).Returns("access");
        return new DemoService(new DemoOptions { Enabled = enabled, MaxActiveAccounts = max },
            _users.Object, _recurring.Object, tokens.Object, _refresh.Object, new FixedTime(), NullLogger<DemoService>.Instance);
    }

    private void ActiveDemos(int count) =>
        _users.Setup(r => r.CountAsync(It.IsAny<Expression<Func<User, bool>>>())).ReturnsAsync(count);

    [Test]
    public async Task Start_CreatesASignedInAccountOfTheVisitorsOwn()
    {
        User? saved = null;
        _users.Setup(r => r.AddAsync(It.IsAny<User>())).Callback((User u) => saved = u).ReturnsAsync((User u) => u);

        var result = await Service().StartAsync(CurrencyCode.MYR, "zh-CN");

        result.Should().Be(("access", "refresh"));
        DemoAccounts.IsDemo(saved!.Email).Should().BeTrue();
        saved.DefaultCurrency.Should().Be(CurrencyCode.MYR);
        saved.VoiceLanguage.Should().Be("cn");
        _refresh.Verify(r => r.IssueAsync(saved.Id));
        _users.Verify(r => r.DeleteWithDataAsync(DemoAccounts.EmailSuffix, Now.AddHours(-24)));
        _recurring.Verify(r => r.AddRangeAsync(It.Is<IEnumerable<RecurringTransaction>>(items => items.All(i => i.UserId == saved.Id))));
    }

    [Test]
    public async Task Start_SwitchedOffOrFull_IsRefusedWithoutCreatingAnything()
    {
        ActiveDemos(2);

        await FluentActions.Awaiting(() => Service(enabled: false).StartAsync(CurrencyCode.USD, "en")).Should().ThrowAsync<DemoUnavailableException>();
        await FluentActions.Awaiting(() => Service(max: 2).StartAsync(CurrencyCode.USD, "en")).Should().ThrowAsync<DemoUnavailableException>();

        _users.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [Test]
    public async Task Start_CleanupFails_StillOpensTheDemo()
    {
        _users.Setup(r => r.DeleteWithDataAsync(It.IsAny<string>(), It.IsAny<DateTimeOffset>())).ThrowsAsync(new TimeoutException());

        (await Service().StartAsync(CurrencyCode.USD, null)).Token.Should().Be("access");
    }

    [TestCase(CurrencyCode.USD, CurrencyCode.USD, 12.50)]
    [TestCase(CurrencyCode.JPY, CurrencyCode.JPY, 1250)]
    [TestCase(CurrencyCode.EUR, CurrencyCode.USD, 12.50)]
    public void Data_UsesOneCurrencyAtARealisticScale(CurrencyCode requested, CurrencyCode used, decimal lunch)
    {
        var user = DemoData.CreateUser(requested, "en", Now);

        user.DefaultCurrency.Should().Be(used);
        user.Accounts.Should().OnlyContain(a => a.Currency == used);
        user.Transactions.Should().HaveCount(34);
        user.Transactions.Count(t => t.Account!.Type == AccountType.CreditCard).Should().Be(18);
        user.Transactions.Should().OnlyContain(t => t.Currency == used && t.Amount > 0 && t.TransactionDate < Now);
        user.Transactions.Single(t => t.Description == "Noodle soup lunch").Amount.Should().Be(lunch);
    }

    [Test]
    public void Data_BalancesIncludeTheTransactionsAndNobodyCanSignInWithAPassword()
    {
        var user = DemoData.CreateUser(CurrencyCode.USD, "en", Now);

        user.Accounts.Sum(a => a.Balance).Should().Be(
            2500m + user.Transactions.Sum(t => t.Type == TransactionType.Income ? t.Amount : -t.Amount));
        OAuthAccountResolver.HasUsablePassword(user.PasswordHash).Should().BeFalse();
        user.OnboardingCompletedAt.Should().NotBeNull();
        DemoData.CreateUser(CurrencyCode.USD, "en", Now).Email.Should().NotBe(user.Email);
    }

    [Test]
    public void Data_RecurringItemsAreDueInTheComingMonth()
    {
        var user = DemoData.CreateUser(CurrencyCode.USD, "en", Now);

        DemoData.CreateRecurring(user, Now).Should()
            .OnlyContain(r => r.NextExecutionDate > Now && r.NextExecutionDate < Now.AddMonths(1));
    }

    [TestCase("someone@example.com", false)]
    [TestCase("demo@voxspend.com", false)]
    [TestCase(null, false)]
    [TestCase("demo-1@DEMO.voxspend.invalid", true)]
    public void IsDemo_OnlyForTheReservedDomain(string? email, bool expected) =>
        DemoAccounts.IsDemo(email).Should().Be(expected);
}
