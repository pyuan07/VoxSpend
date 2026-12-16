using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.Currency;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;
using VoxSpend.Tests.Unit.TransactionExtraction;

namespace VoxSpend.Tests.Unit.Currency;

[TestFixture]
public class CurrencyWordsTests
{
    [TestCase(null, CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.MYR, false)]
    [TestCase("", CurrencyCode.USD, CurrencyCode.MYR, CurrencyCode.USD, false)]
    [TestCase("usd", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.USD, false)]
    [TestCase("美金", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.USD, false)]
    [TestCase("日元", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.JPY, false)]
    [TestCase("RM", CurrencyCode.USD, CurrencyCode.USD, CurrencyCode.MYR, false)]
    [TestCase("新币", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.SGD, false)]
    [TestCase("块", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.MYR, false)]
    [TestCase("$", CurrencyCode.SGD, CurrencyCode.MYR, CurrencyCode.SGD, false)]
    [TestCase("dollars", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.USD, true)]
    [TestCase("$", CurrencyCode.MYR, CurrencyCode.SGD, CurrencyCode.SGD, true)]
    [TestCase("元", CurrencyCode.TWD, CurrencyCode.MYR, CurrencyCode.TWD, false)]
    [TestCase("元", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.MYR, true)]
    [TestCase("¥", CurrencyCode.CNY, CurrencyCode.MYR, CurrencyCode.CNY, false)]
    [TestCase("¥", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.JPY, true)]
    [TestCase("doubloons", CurrencyCode.MYR, CurrencyCode.MYR, CurrencyCode.MYR, true)]
    public void Resolve(string? said, CurrencyCode account, CurrencyCode report, CurrencyCode expected, bool guessed)
    {
        var result = CurrencyWords.Resolve(said, account, report);

        result.Currency.Should().Be(expected);
        result.Guessed.Should().Be(guessed);
    }
}

[TestFixture]
public class ExtractedCurrencyMappingTests
{
    // MYR default account + a USD account; report currency MYR
    private static ExtractionContext Context(int? preferred = null) =>
        new ExtractionContext(TestContexts.Friday().Now, TestContexts.Friday().TimeZone, CurrencyCode.MYR,
            TestContexts.Friday().Categories,
            new[]
            {
                new AccountOption(1, "Maybank", true, CurrencyCode.MYR),
                new AccountOption(3, "Wise USD", false, CurrencyCode.USD),
            }) { PreferredAccountId = preferred };

    private static CreateTransactionDto Map(ExtractionContext context, string? currency, int? accountId = null) =>
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction
        {
            Amount = 20, Currency = currency, Type = "expense", AccountId = accountId, Date = "2026-11-20", Confidence = 0.95,
        }, context)!;

    [Test]
    public void NoCurrency_UsesThePayingAccountsCurrency()
    {
        Map(Context(), null).Should().Match<CreateTransactionDto>(d => d.AccountId == 1 && d.Currency == CurrencyCode.MYR);
        Map(Context(), null, accountId: 3).Should().Match<CreateTransactionDto>(d => d.AccountId == 3 && d.Currency == CurrencyCode.USD);
    }

    [Test]
    public void TheSheetsAccountIsUsedWhenTheNoteNamesNone()
    {
        Map(Context(preferred: 3), null).Should().Match<CreateTransactionDto>(d => d.AccountId == 3 && d.Currency == CurrencyCode.USD);
        Map(Context(preferred: 3), null, accountId: 1).AccountId.Should().Be(1);
    }

    [Test]
    public void AGuessedCurrency_IsFlaggedForReview()
    {
        var dto = Map(Context(), "$");

        dto.Currency.Should().Be(CurrencyCode.USD);
        dto.Confidence.Should().Be(ExtractedTransactionMapper.GuessedCurrencyConfidence);
        Map(Context(), "USD").Confidence.Should().Be(0.95);
    }
}

[TestFixture]
public class CurrencyRateByDateTests : TestBase
{
    private AppDbContext _db = null!;
    private CurrencyRateService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        AddRate("MYR", "USD", 0.21m, new DateTimeOffset(2026, 11, 1, 6, 0, 0, TimeSpan.Zero), active: false);
        AddRate("MYR", "USD", 0.24m, new DateTimeOffset(2026, 12, 1, 6, 0, 0, TimeSpan.Zero), active: true);
        AddRate("JPY", "MYR", 0.03m, new DateTimeOffset(2026, 12, 1, 6, 0, 0, TimeSpan.Zero), active: true);
        _db.Accounts.Add(new Account { Name = "Wise", UserId = Guid.NewGuid(), Currency = CurrencyCode.SGD, IsActive = true });
        _db.Users.Add(new User { Id = Guid.NewGuid(), Email = "a@b.test", Username = "a", PasswordHash = "x", DefaultCurrency = CurrencyCode.TWD });
        _db.SaveChanges();
        _service = new CurrencyRateService(new ExchangeRateRepository(_db), new HttpClient(), new ConfigurationBuilder().Build(),
            NullLogger<CurrencyRateService>.Instance, new Repository<Account>(_db), new Repository<User>(_db));
    }

    [TearDown]
    public override void TearDown()
    {
        _db.Dispose();
        base.TearDown();
    }

    private void AddRate(string from, string to, decimal rate, DateTimeOffset at, bool active) =>
        _db.ExchangeRates.Add(new ExchangeRate { FromCurrency = from, ToCurrency = to, Rate = rate, FetchedAt = at, IsActive = active, Source = "test" });

    [Test]
    public async Task UsesTheRateOfTheTransactionsDay_EvenWhenNewerRatesExist()
    {
        (await _service.GetRateOnAsync("MYR", "USD", new DateOnly(2026, 11, 15)))!.Rate.Should().Be(0.21m);
        (await _service.GetRateOnAsync("MYR", "USD", new DateOnly(2026, 12, 3)))!.Rate.Should().Be(0.24m);
    }

    [Test]
    public async Task FallsBackToTheReverseRate_ThenToTheEarliestRate_ThenNull()
    {
        (await _service.GetRateOnAsync("MYR", "JPY", new DateOnly(2026, 12, 2)))!.Rate.Should().BeApproximately(33.3333m, 0.001m);
        (await _service.GetRateOnAsync("MYR", "USD", new DateOnly(2026, 1, 1)))!.Rate.Should().Be(0.21m);
        (await _service.GetRateOnAsync("MYR", "EUR", new DateOnly(2026, 12, 2))).Should().BeNull();
        (await _service.GetRateOnAsync("myr", "MYR", new DateOnly(2026, 12, 2)))!.Rate.Should().Be(1m);
    }

    [Test]
    public async Task CurrenciesInUse_IncludeAccountAndReportCurrencies()
    {
        (await _service.GetCurrenciesInUseAsync()).Should().Contain(new[] { "SGD", "TWD" });
    }

    [Test]
    public async Task ExchangeRateRepository_QueriesLatestActiveOnly_AndReplacesActiveBatchPreservingHistory()
    {
        var repo = new ExchangeRateRepository(_db);
        var dec1 = new DateTimeOffset(2026, 12, 1, 6, 0, 0, TimeSpan.Zero);
        var dec10 = new DateTimeOffset(2026, 12, 10, 6, 0, 0, TimeSpan.Zero);

        (await repo.GetLatestActiveRateAsync("myr", "usd"))!.Rate.Should().Be(0.24m);
        (await repo.GetLatestActiveFetchedAtAsync()).Should().Be(dec1);

        var replacement = new[]
        {
            new ExchangeRate
            {
                FromCurrency = "MYR",
                ToCurrency = "USD",
                Rate = 0.25m,
                FetchedAt = dec10,
                Source = "fixer.io-calculated",
                IsActive = true,
                CreatedAt = dec10,
                UpdatedAt = dec10,
            }
        };

        await repo.ReplaceActiveRatesAsync(replacement, dec10);

        (await repo.GetLatestActiveRateAsync("MYR", "USD"))!.Rate.Should().Be(0.25m);
        (await repo.GetLatestActiveRateAsync("JPY", "MYR")).Should().BeNull();
        (await repo.GetLatestActiveFetchedAtAsync()).Should().Be(dec10);
        // Historical rates remain intact for historical date lookups
        (await _service.GetRateOnAsync("MYR", "USD", new DateOnly(2026, 12, 3)))!.Rate.Should().Be(0.24m);

        // Clearing active rates via empty batch sets active fetched-at to null
        await repo.ReplaceActiveRatesAsync(Array.Empty<ExchangeRate>(), dec10.AddDays(1));
        (await repo.GetLatestActiveFetchedAtAsync()).Should().BeNull();
    }
}

[TestFixture]
public class TransactionCurrencyConverterTests
{
    private Mock<ICurrencyRateService> _rates = null!;
    private TransactionCurrencyConverter _converter = null!;
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [SetUp]
    public void Setup()
    {
        _rates = new Mock<ICurrencyRateService>();
        // 1 MYR = 0.25 USD
        _rates.Setup(r => r.GetRateOnAsync("MYR", "USD", new DateOnly(2026, 12, 1))).ReturnsAsync(new RateQuote(0.25m, Day));
        var accounts = new Mock<IAccountService>();
        accounts.Setup(a => a.GetAccountByIdAsync(1, It.IsAny<Guid>())).ReturnsAsync(new Account { Id = 1, Name = "Maybank", Currency = CurrencyCode.MYR });
        _converter = new TransactionCurrencyConverter(accounts.Object, _rates.Object);
    }

    [Test]
    public async Task SameCurrency_HasNoAccountSide()
    {
        (await _converter.ResolveAsync(20, CurrencyCode.MYR, CurrencyCode.MYR, Day, 5, CurrencyCode.USD, 2)).Should().Be(AccountSide.None);
    }

    [Test]
    public async Task OtherCurrency_ConvertsAtTheDaysRate()
    {
        var side = await _converter.ResolveAsync(20, CurrencyCode.USD, CurrencyCode.MYR, Day, null, null, null);

        side.Should().Be(new AccountSide(80m, CurrencyCode.MYR, 0.25m, Day));
    }

    [Test]
    public async Task AnAmountTheClientGave_Wins_AndItsRateIsDerived()
    {
        var side = await _converter.ResolveAsync(20, CurrencyCode.USD, CurrencyCode.MYR, Day, 85.02m, CurrencyCode.MYR, null);

        side.OriginalAmount.Should().Be(85.02m);
        side.ExchangeRate.Should().BeApproximately(0.2352m, 0.0001m);
        _rates.Verify(r => r.GetRateOnAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateOnly>()), Times.Never);
    }

    [Test]
    public async Task AStaleAccountSideInAnotherCurrency_IsRecomputed()
    {
        var side = await _converter.ResolveAsync(20, CurrencyCode.USD, CurrencyCode.MYR, Day, 27m, CurrencyCode.SGD, 0.74m);

        side.OriginalAmount.Should().Be(80m);
    }

    [Test]
    public async Task NoRate_IsRefusedRatherThanConverted1To1()
    {
        var act = () => _converter.ResolveAsync(20, CurrencyCode.EUR, CurrencyCode.MYR, Day, null, null, null);

        await act.Should().ThrowAsync<ExchangeRateUnavailableException>();
    }

    [Test]
    public async Task AccountCurrency_ComesFromTheUsersAccount()
    {
        (await _converter.GetAccountCurrencyAsync(1, Guid.NewGuid())).Should().Be(CurrencyCode.MYR);
        var act = () => _converter.GetAccountCurrencyAsync(9, Guid.NewGuid());
        await act.Should().ThrowAsync<ValidationException>();
    }

    [TestCase(CurrencyCode.JPY, 0)]
    [TestCase(CurrencyCode.MYR, 2)]
    public void DecimalPlaces(CurrencyCode currency, int places) =>
        TransactionCurrencyConverter.DecimalPlaces(currency).Should().Be(places);
}

[TestFixture]
public class TransactionServiceConversionTests : TestBase
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<IAccountBalanceService> _balance = null!;
    private TransactionService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        var repo = TestMockFactory.CreateTransactionRepositoryMock();
        repo.Setup(r => r.AddAsync(It.IsAny<Transaction>())).ReturnsAsync((Transaction t) => t);
        repo.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<Transaction>>())).ReturnsAsync((IEnumerable<Transaction> ts) => ts);
        var categories = new Mock<ICategoryService>();
        categories.Setup(c => c.GetCategoryByIdAsync(1, _userId)).ReturnsAsync(new CategoryDto { Id = 1, Name = "Food" });
        categories.Setup(c => c.GetCategoriesAsync(_userId)).ReturnsAsync(new[] { new CategoryDto { Id = 1, Name = "Food" } });
        _balance = new Mock<IAccountBalanceService>();

        var rates = new Mock<ICurrencyRateService>();
        rates.Setup(r => r.GetRateOnAsync("MYR", "USD", It.IsAny<DateOnly>())).ReturnsAsync(new RateQuote(0.25m, DateTimeOffset.UtcNow));
        var accounts = new Mock<IAccountService>();
        accounts.Setup(a => a.GetAccountByIdAsync(10, _userId)).ReturnsAsync(new Account { Id = 10, Name = "Maybank", Currency = CurrencyCode.MYR });

        _service = new TransactionService(repo.Object, categories.Object, new Mock<ITagService>().Object, _balance.Object,
            new TransactionCurrencyConverter(accounts.Object, rates.Object));
    }

    private static CreateTransactionDto UsdLunch() => new()
    {
        Description = "Lunch", Amount = 20m, Currency = CurrencyCode.USD, Type = TransactionType.Expense,
        CategoryId = 1, AccountId = 10, Date = DateTimeOffset.UtcNow,
    };

    [Test]
    public async Task A20UsdLunchOnAMyrAccount_TakesRm80_NotRm20()
    {
        var created = await _service.CreateTransactionAsync(UsdLunch(), _userId);

        created.OriginalAmount.Should().Be(80m);
        created.OriginalCurrency.Should().Be(CurrencyCode.MYR);
        _balance.Verify(b => b.ApplyTransactionAsync(10, It.Is<MoneyAmounts>(m => m.In(CurrencyCode.MYR) == 80m), TransactionType.Expense, _userId));
    }

    [Test]
    public async Task BatchSaves_ConvertEachDraft()
    {
        var saved = (await _service.CreateTransactionByBatchAsync(new[] { UsdLunch(), UsdLunch() }, _userId)).ToList();

        saved.Should().OnlyContain(t => t.OriginalAmount == 80m && t.OriginalCurrency == CurrencyCode.MYR);
    }
}

/// <summary>Finding and fixing past foreign-currency transactions that moved a balance 1:1 (the old voice bug).</summary>
[TestFixture]
public class CurrencyReviewTests : TestBase
{
    private AppDbContext _db = null!;
    private TransactionService _service = null!;
    private readonly Guid _userId = Guid.NewGuid();
    private Account _myr = null!;
    private Mock<IAccountBalanceService> _balance = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _balance = new Mock<IAccountBalanceService>();
        _db = CreateInMemoryDbContext();
        _myr = new Account { Name = "Maybank", UserId = _userId, Currency = CurrencyCode.MYR, Balance = 80m, IsActive = true };
        _db.Accounts.Add(_myr);
        _db.Categories.Add(new Category { Id = 1, Name = "Food", Color = "#f00", Type = TransactionType.Expense, Description = "Food", Icon = "tag", IsSystem = true });
        _db.SaveChanges();
        // The bug: 20 USD saved on a MYR account with no MYR amount, so RM20 left the balance
        _db.Transactions.Add(Tx(1, 20m, CurrencyCode.USD, null, null));
        // Correct already: a MYR amount is stored
        _db.Transactions.Add(Tx(2, 10m, CurrencyCode.USD, 40m, CurrencyCode.MYR));
        // Same currency: nothing to review
        _db.Transactions.Add(Tx(3, 5m, CurrencyCode.MYR, null, null));
        _db.SaveChanges();

        var rates = new Mock<ICurrencyRateService>();
        rates.Setup(r => r.GetRateOnAsync("MYR", "USD", It.IsAny<DateOnly>())).ReturnsAsync(new RateQuote(0.25m, DateTimeOffset.UtcNow));
        var accounts = new Mock<IAccountService>();
        accounts.Setup(a => a.GetAccountByIdAsync(_myr.Id, _userId)).ReturnsAsync(_myr);
        var categories = new Mock<ICategoryService>();
        categories.Setup(c => c.GetCategoryByIdAsync(1, _userId)).ReturnsAsync(new CategoryDto { Id = 1, Name = "Food" });

        _service = new TransactionService(new TransactionRepository(_db), categories.Object, new Mock<ITagService>().Object,
            _balance.Object, new TransactionCurrencyConverter(accounts.Object, rates.Object));
    }

    [TearDown]
    public override void TearDown()
    {
        _db.Dispose();
        base.TearDown();
    }

    private Transaction Tx(long id, decimal amount, CurrencyCode currency, decimal? original, CurrencyCode? originalCurrency) => new()
    {
        Id = id, UserId = _userId, AccountId = _myr.Id, CategoryId = 1, Description = $"t{id}", Amount = amount, Currency = currency,
        OriginalAmount = original, OriginalCurrency = originalCurrency, Type = TransactionType.Expense,
        TransactionDate = new DateTimeOffset(2026, 11, 20, 4, 0, 0, TimeSpan.Zero),
    };

    [Test]
    public async Task Find_ListsOnlyThe1To1Rows_WithTheSuggestedAmount()
    {
        var found = await _service.FindCurrencyMismatchesAsync(_userId);

        found.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Id = 1L, Currency = "USD", AccountCurrency = "MYR", AppliedAmount = 20m, SuggestedAccountAmount = 80m,
        });
    }

    [Test]
    public async Task Fix_ReversesThe1To1Amount_AndAppliesTheConvertedOne()
    {
        var fixedCount = await _service.FixCurrencyMismatchesAsync(_userId, new long[] { 1, 2, 3 });

        fixedCount.Should().Be(1);
        _balance.Verify(b => b.ReverseTransactionAsync(_myr.Id, It.Is<MoneyAmounts>(m => m.In(CurrencyCode.MYR) == 20m), TransactionType.Expense, _userId));
        _balance.Verify(b => b.ApplyTransactionAsync(_myr.Id, It.Is<MoneyAmounts>(m => m.In(CurrencyCode.MYR) == 80m), TransactionType.Expense, _userId));
        _db.Transactions.Single(t => t.Id == 1).OriginalAmount.Should().Be(80m);
        (await _service.FindCurrencyMismatchesAsync(_userId)).Should().BeEmpty();
    }
}

[TestFixture]
public class AccountCurrencyLockTests : TestBase
{
    private AppDbContext _db = null!;
    private AccountService _service = null!;
    private readonly Guid _userId = Guid.NewGuid();
    private Account _used = null!;
    private Account _fresh = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        _used = new Account { Name = "Used", UserId = _userId, Currency = CurrencyCode.MYR, IsActive = true, Icon = "wallet", Color = "#000" };
        _fresh = new Account { Name = "Fresh", UserId = _userId, Currency = CurrencyCode.MYR, IsActive = true, Icon = "wallet", Color = "#000" };
        _db.Accounts.AddRange(_used, _fresh);
        _db.SaveChanges();
        _db.Transactions.Add(new Transaction
        {
            UserId = _userId, AccountId = _used.Id, CategoryId = 1, Description = "x", Amount = 1m, Currency = CurrencyCode.MYR,
            Type = TransactionType.Expense, TransactionDate = DateTimeOffset.UtcNow,
        });
        _db.SaveChanges();
        _service = new AccountService(new AccountRepository(_db), new TransactionRepository(_db), new Mock<ITransferService>().Object);
    }

    [TearDown]
    public override void TearDown()
    {
        _db.Dispose();
        base.TearDown();
    }

    private static UpdateAccountDto ToUsd(Account a) => new()
    {
        Name = a.Name, Currency = CurrencyCode.USD, Icon = "wallet", Color = "#000", IsActive = true,
    };

    [Test]
    public async Task AUsedAccount_KeepsItsCurrency_AFreshOneCanChange()
    {
        var act = () => _service.UpdateAccountAsync(_used.Id, ToUsd(_used), _userId);
        await act.Should().ThrowAsync<ValidationException>();

        (await _service.UpdateAccountAsync(_fresh.Id, ToUsd(_fresh), _userId)).Currency.Should().Be(CurrencyCode.USD);
    }

    [Test]
    public async Task TheAccountListSaysWhichCurrenciesAreLocked()
    {
        var accounts = (await _service.GetUserAccountsAsync(_userId)).ToDictionary(a => a.Name, a => a.CurrencyLocked);

        accounts.Should().Equal(new Dictionary<string, bool> { ["Used"] = true, ["Fresh"] = false });
    }
}
