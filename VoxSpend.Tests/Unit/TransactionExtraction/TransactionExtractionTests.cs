using FluentAssertions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Tests.AiEval;

namespace VoxSpend.Tests.Unit.TransactionExtraction;

internal static class TestContexts
{
    // Friday 20 Nov 2026, 14:00 in Kuala Lumpur (UTC+8)
    public static ExtractionContext Friday() => new(
        new DateTimeOffset(2026, 11, 20, 14, 0, 0, TimeSpan.FromHours(8)),
        TimeZoneInfo.CreateCustomTimeZone("UTC+08", TimeSpan.FromHours(8), "UTC+08", "UTC+08"),
        CurrencyCode.MYR,
        EvalSuite.SeededCategories(),
        new[]
        {
            new AccountOption(1, "Maybank Debit", IsDefault: true),
            new AccountOption(2, "Cash", IsDefault: false),
        });
}

[TestFixture]
public class TransactionExtractionPromptTests
{
    [Test]
    public void Build_ListsCategoriesAccountsAndResolvedDates()
    {
        var prompt = TransactionExtractionPrompt.Build(TestContexts.Friday());

        prompt.Should().Contain("Today: 2026-11-20 (Friday)");
        prompt.Should().Contain("1 day(s) ago: 2026-11-19 (Thursday)");
        prompt.Should().Contain("6 day(s) ago: 2026-11-14 (Saturday)");
        prompt.Should().Contain("This week starts on Monday 2026-11-16");
        prompt.Should().Contain("- 101: Food & Dining");
        prompt.Should().Contain("- 201: Salary");
        prompt.Should().Contain("- 1: Maybank Debit (MYR, default)");
        prompt.Should().Contain("- 2: Cash (MYR)");
        prompt.Should().Contain("Report currency: MYR");
    }
}

[TestFixture]
public class ExtractedTransactionMapperTests
{
    private readonly ExtractionContext _context = TestContexts.Friday();

    [Test]
    public void ValidItem_IsMappedWithLocalDateTime()
    {
        var dto = ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction
        {
            Description = "Lunch", Amount = 12.5m, Type = "expense", Date = "2026-11-19", Time = "12:30",
            CategoryId = 101, Notes = "McDonald's", SourceText = "lunch 12.50", Confidence = 1.4,
        }, _context)!;

        dto.Confidence.Should().Be(1);

        dto.Amount.Should().Be(12.5m);
        dto.Type.Should().Be(TransactionType.Expense);
        dto.CategoryId.Should().Be(101);
        dto.AccountId.Should().Be(1);
        dto.Currency.Should().Be(CurrencyCode.MYR);
        dto.Date.Should().Be(new DateTimeOffset(2026, 11, 19, 12, 30, 0, TimeSpan.FromHours(8)));
        dto.ProcessedText.Should().Be("lunch 12.50");
        dto.IsVoiceGenerated.Should().BeTrue();
    }

    [Test]
    public void UnknownCategory_FallsBackToOtherOfSameType()
    {
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = 5, Type = "expense", CategoryId = 9999 }, _context)!
            .CategoryId.Should().Be(199);
    }

    [Test]
    public void IncomeWithExpenseCategory_UsesOtherIncome()
    {
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = 5, Type = "income", CategoryId = 101 }, _context)!
            .CategoryId.Should().Be(299);
    }

    [Test]
    public void UnknownAccount_UsesDefaultAccount_KnownAccountIsKept()
    {
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = 5, AccountId = 42 }, _context)!.AccountId.Should().Be(1);
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = 5, AccountId = 2 }, _context)!.AccountId.Should().Be(2);
    }

    [Test]
    public void ZeroOrMissingAmount_IsDropped_NegativeIsMadePositive()
    {
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = 0 }, _context).Should().BeNull();
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = null }, _context).Should().BeNull();
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = -8 }, _context)!.Amount.Should().Be(8);
    }

    [TestCase("usd", CurrencyCode.USD)]
    [TestCase("not-a-currency", CurrencyCode.MYR)]
    [TestCase(null, CurrencyCode.MYR)]
    public void Currency_IsParsedOrDefaults(string? code, CurrencyCode expected)
    {
        ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = 5, Currency = code }, _context)!
            .Currency.Should().Be(expected);
    }

    [Test]
    public void MissingDateAndTime_UseTodayAtNoon_MissingDescriptionUsesCategoryName()
    {
        var dto = ExtractedTransactionMapper.ToCreateDto(new ExtractedTransaction { Amount = 5, CategoryId = 102 }, _context)!;

        dto.Date.Should().Be(new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.FromHours(8)));
        dto.Description.Should().Be("Transportation");
    }
}

[TestFixture]
public class TransactionExtractorTests
{
    private const string Note = "lunch 12";

    [Test]
    public async Task InvalidJsonOnce_IsRetried()
    {
        var ai = new Mock<IAiService>();
        ai.SetupSequence(a => a.ProcessAsync<ExtractionResponse>(Note, It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExtractionResponse?)null)
            .ReturnsAsync(new ExtractionResponse { Transactions = { new ExtractedTransaction { Amount = 12, CategoryId = 101 } } });

        var result = await new TransactionExtractor(ai.Object).ExtractAsync(Note, TestContexts.Friday());

        result.Should().ContainSingle().Which.Amount.Should().Be(12);
        ai.Verify(a => a.ProcessAsync<ExtractionResponse>(Note, It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Test]
    public async Task InvalidJsonTwice_ReturnsEmpty()
    {
        var ai = new Mock<IAiService>();
        ai.Setup(a => a.ProcessAsync<ExtractionResponse>(Note, It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExtractionResponse?)null);

        var result = await new TransactionExtractor(ai.Object).ExtractAsync(Note, TestContexts.Friday());

        result.Should().BeEmpty();
    }

    [Test]
    public async Task CancelledRequest_PassesTheTokenAndIsNotRetried()
    {
        using var cts = new CancellationTokenSource();
        var ai = new Mock<IAiService>();
        ai.Setup(a => a.ProcessAsync<ExtractionResponse>(Note, It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), cts.Token))
            .ReturnsAsync(() => { cts.Cancel(); return null; });

        var act = () => new TransactionExtractor(ai.Object).ExtractAsync(Note, TestContexts.Friday(), cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        ai.Verify(a => a.ProcessAsync<ExtractionResponse>(Note, It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}

[TestFixture]
public class TransactionProcessingServiceTests
{
    [Test]
    public async Task UserWithNoAccounts_GetsAClearError_InsteadOfSomeoneElsesAccount()
    {
        var userId = Guid.NewGuid();
        var users = new Mock<IUserService>();
        users.Setup(u => u.GetUserByIdAsync(userId))
            .ReturnsAsync(new User { Username = "test", PasswordHash = "x", DefaultCurrency = CurrencyCode.MYR });
        var accounts = new Mock<IAccountService>();
        accounts.Setup(a => a.GetUserAccountsAsync(userId)).ReturnsAsync(Array.Empty<AccountDto>());
        var ai = new Mock<IAiService>();
        var aiProvider = new Mock<IUserAiService>();
        aiProvider.Setup(p => p.GetAsync(It.IsAny<Guid>(), It.IsAny<AiSelection?>())).ReturnsAsync(ai.Object);

        var service = new TransactionProcessingService(
            aiProvider.Object, Mock.Of<IVoiceService>(), users.Object, accounts.Object, Mock.Of<ICategoryService>());

        var act = () => service.ExtractFromTextAsync("lunch 12", userId);

        await act.Should().ThrowAsync<ValidationException>();
        ai.VerifyNoOtherCalls();
    }
}

[TestFixture]
public class ExtractionScorerTests
{
    private static readonly EvalCase TwoLunches = new()
    {
        Id = "two",
        Input = "...",
        Expected =
        {
            new ExpectedTransaction { Amount = 12, CategoryIds = new() { 101 }, Date = "2026-11-19" },
            new ExpectedTransaction { Amount = 8, CategoryIds = new() { 101 } },
        },
    };

    private static CreateTransactionDto Txn(decimal amount, int categoryId, string date = "2026-11-19") => new()
    {
        Amount = amount, CategoryId = categoryId, Type = TransactionType.Expense,
        Date = DateTimeOffset.Parse(date + "T12:00:00+08:00"),
    };

    [Test]
    public void ExactMatch_InAnyOrder_Passes()
    {
        var result = ExtractionScorer.Score(TwoLunches, new[] { Txn(8, 101), Txn(12, 101) }, TimeSpan.Zero);

        result.Passed.Should().BeTrue();
        result.Fields["category"].Should().Be((2, 2));
    }

    [Test]
    public void WrongCategoryAndMissingTransaction_AreReported()
    {
        var result = ExtractionScorer.Score(TwoLunches, new[] { Txn(12, 106) }, TimeSpan.Zero);

        result.Passed.Should().BeFalse();
        result.CountCorrect.Should().BeFalse();
        result.Fields["amount"].Should().Be((2, 1));
        result.Mistakes.Should().Contain(m => m.Contains("category 106"));
    }
}

[TestFixture]
public class EvalCasesTests
{
    [Test]
    public void EveryEvalCase_UsesRealCategoriesAndAccounts()
    {
        var suite = EvalSuite.Load();
        var categoryIds = EvalSuite.SeededCategories().Select(c => c.Id).ToHashSet();
        var accountIds = suite.Accounts.Select(a => a.Id).ToHashSet();

        suite.Cases.Should().NotBeEmpty();
        suite.Cases.Select(c => c.Id).Should().OnlyHaveUniqueItems();
        foreach (var expected in suite.Cases.SelectMany(c => c.Expected))
        {
            expected.CategoryIds?.Should().OnlyContain(id => categoryIds.Contains(id));
            if (expected.AccountId != null)
                accountIds.Should().Contain(expected.AccountId.Value);
        }

        suite.ToContext().Now.DayOfWeek.Should().Be(DayOfWeek.Friday);
    }
}
