using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.RecurringTransactions;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Repositories.Implementations;

namespace VoxSpend.Tests.Unit.Services.RecurringTransactions;

[TestFixture]
public class RecurringTransactionServiceTests
{
    private const string Zone = "Asia/Kuala_Lumpur";
    private static readonly TimeZoneInfo KualaLumpur = TimeZoneInfo.FindSystemTimeZoneById(Zone);

    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Stranger = Guid.NewGuid();

    private const int OwnerAccountId = 1;
    private const int StrangerAccountId = 2;
    private const int SystemExpenseCategoryId = 10;
    private const int StrangerCategoryId = 11;
    private const int SystemIncomeCategoryId = 12;

    private AppDbContext _db = null!;
    private TestClock _clock = null!;
    private Mock<ITransactionService> _transactions = null!;
    private List<(CreateTransactionDto Dto, Guid UserId)> _created = null!;
    private RecurringTransactionService _service = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        _db = new AppDbContext(options, Mock.Of<IHttpContextAccessor>());
        SeedReferenceData();

        _clock = new TestClock(Local(2026, 1, 31).AddHours(1));

        _created = new List<(CreateTransactionDto, Guid)>();
        _transactions = new Mock<ITransactionService>();
        _transactions
            .Setup(s => s.CreateTransactionAsync(It.IsAny<CreateTransactionDto>(), It.IsAny<Guid>()))
            .ReturnsAsync((CreateTransactionDto dto, Guid userId) =>
            {
                _created.Add((dto, userId));
                return new Transaction { Id = _created.Count, Description = dto.Description, UserId = userId };
            });

        var accounts = new Mock<IAccountService>();
        accounts
            .Setup(s => s.GetAccountByIdAsync(It.IsAny<int>(), It.IsAny<Guid>()))
            .ReturnsAsync((int id, Guid userId) => _db.Accounts.FirstOrDefault(a => a.Id == id && a.UserId == userId));

        _service = new RecurringTransactionService(
            new RecurringTransactionRepository(_db),
            new RecurringTransactionExecutionRepository(_db),
            _transactions.Object,
            accounts.Object,
            new CategoryRepository(_db),
            _clock,
            NullLogger<RecurringTransactionService>.Instance);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    #region Generator

    [Test]
    public async Task ExecutionRepository_FailedTransaction_ClearsWhatTheAttemptLeftTracked()
    {
        var repository = new RecurringTransactionExecutionRepository(_db);
        var act = () => repository.ExecuteInTransactionAsync<int>(() =>
        {
            _db.Accounts.Add(new Account { Id = 999, UserId = Owner, Name = "Half-made" });
            throw new InvalidOperationException("duplicate occurrence");
        });

        await act.Should().ThrowAsync<InvalidOperationException>();
        _db.ChangeTracker.Entries().Should().BeEmpty("the next occurrence must not re-send the failed one's rows");
    }

    [Test]
    public async Task Process_CatchesUpEveryMissedOccurrence_OnTheRightLocalDays()
    {
        await CreateMonthlyOn31stAsync();
        _clock.Now = Local(2026, 4, 15);

        await _service.ProcessDueRecurringTransactionsAsync();

        _created.Select(c => RecurrenceSchedule.ToLocalDate(c.Dto.Date, KualaLumpur)).Should().Equal(
            new DateOnly(2026, 1, 31),
            new DateOnly(2026, 2, 28),
            new DateOnly(2026, 3, 31));
        _created.Should().OnlyContain(c => c.Dto.Date.Offset == TimeSpan.Zero);

        var rule = await _db.RecurringTransactions.SingleAsync();
        rule.NextExecutionDate.Should().Be(Local(2026, 4, 30));
        rule.ExecutionCount.Should().Be(3);
        rule.LastExecutedDate.Should().Be(Local(2026, 3, 31));
        _db.RecurringTransactionExecutions.Should().HaveCount(3)
            .And.OnlyContain(e => e.Status == ExecutionStatus.Executed && e.TransactionId != null);
    }

    [Test]
    public async Task Process_RunTwice_DoesNotDuplicate()
    {
        await CreateMonthlyOn31stAsync();
        _clock.Now = Local(2026, 3, 1);

        await _service.ProcessDueRecurringTransactionsAsync();
        await _service.ProcessDueRecurringTransactionsAsync();

        _created.Should().HaveCount(2);
        _db.RecurringTransactionExecutions.Should().HaveCount(2);
    }

    [Test]
    public async Task Process_WhenAnOccurrenceAlreadyHasAnExecution_SkipsItAndAdvances()
    {
        // Simulates a restart or a second instance that sees a stale NextExecutionDate:
        // the occurrence was already generated, so it must not be generated again.
        var dto = await CreateMonthlyOn31stAsync();
        _clock.Now = Local(2026, 2, 1);
        await _service.ProcessDueRecurringTransactionsAsync();
        _created.Should().HaveCount(1);

        var rule = await _db.RecurringTransactions.SingleAsync(r => r.Id == dto.Id);
        rule.NextExecutionDate = Local(2026, 1, 31);
        await _db.SaveChangesAsync();

        await _service.ProcessDueRecurringTransactionsAsync();

        _created.Should().HaveCount(1);
        (await _db.RecurringTransactions.SingleAsync()).NextExecutionDate.Should().Be(Local(2026, 2, 28));
    }

    [Test]
    public async Task Process_PassesAccountTypeAndOwner_ToTheNormalTransactionPath()
    {
        await CreateMonthlyOn31stAsync(amount: 49.90m);
        _clock.Now = Local(2026, 2, 1);

        await _service.ProcessDueRecurringTransactionsAsync();

        // ITransactionService.CreateTransactionAsync is what manual entry uses; it updates the balance.
        var (created, userId) = _created.Single();
        userId.Should().Be(Owner);
        created.AccountId.Should().Be(OwnerAccountId);
        created.Amount.Should().Be(49.90m);
        created.Type.Should().Be(TransactionType.Expense);
        created.IsFromRecurring.Should().BeTrue();
        created.Description.Should().Be("Rent");
    }

    [Test]
    public async Task Process_StopsAtTheEndDate_AndCompletesTheRule()
    {
        await CreateMonthlyOn31stAsync(endDate: Local(2026, 2, 28));
        _clock.Now = Local(2026, 6, 1);

        await _service.ProcessDueRecurringTransactionsAsync();

        _created.Should().HaveCount(2);
        var rule = await _db.RecurringTransactions.SingleAsync();
        rule.Status.Should().Be(RecurringTransactionStatus.Completed);
        rule.NextExecutionDate.Should().BeNull();
    }

    [Test]
    public async Task Process_SkipsPausedRules_AndResumeDoesNotBackfill()
    {
        var dto = await CreateMonthlyOn31stAsync();
        await _service.PauseRecurringTransactionAsync(dto.Id, Owner);
        _clock.Now = Local(2026, 4, 15);

        await _service.ProcessDueRecurringTransactionsAsync();
        _created.Should().BeEmpty();

        var resumed = await _service.ResumeRecurringTransactionAsync(dto.Id, Owner);
        resumed.NextExecutionDate.Should().Be(Local(2026, 4, 30));

        await _service.ProcessDueRecurringTransactionsAsync();
        _created.Should().BeEmpty();
    }

    [Test]
    public async Task Process_WhenTheAccountIsGone_RecordsAFailureAndMovesOn()
    {
        await CreateMonthlyOn31stAsync();
        _transactions
            .Setup(s => s.CreateTransactionAsync(It.IsAny<CreateTransactionDto>(), It.IsAny<Guid>()))
            .ThrowsAsync(new ValidationException("Account does not exist"));
        _clock.Now = Local(2026, 2, 1);

        await _service.ProcessDueRecurringTransactionsAsync();
        await _service.ProcessDueRecurringTransactionsAsync();

        var execution = await _db.RecurringTransactionExecutions.SingleAsync();
        execution.Status.Should().Be(ExecutionStatus.Failed);
        execution.StatusReason.Should().Contain("Account does not exist");
        (await _db.RecurringTransactions.SingleAsync()).NextExecutionDate.Should().Be(Local(2026, 2, 28));
    }

    [Test]
    public async Task Process_WhenTheAccountIsGone_CreatesOnlyOneFailureRowAcrossMultipleOverdueMonths()
    {
        await CreateMonthlyOn31stAsync();
        _transactions
            .Setup(s => s.CreateTransactionAsync(It.IsAny<CreateTransactionDto>(), It.IsAny<Guid>()))
            .ThrowsAsync(new ValidationException("Account does not exist"));
        _clock.Now = Local(2026, 4, 1); // Jan, Feb, Mar are all overdue

        await _service.ProcessDueRecurringTransactionsAsync();

        var executions = await _db.RecurringTransactionExecutions.ToListAsync();
        executions.Should().ContainSingle().Which.Status.Should().Be(ExecutionStatus.Failed);
    }

    #endregion

    #region Approvals

    [Test]
    public async Task RequiresApproval_CreatesPendingOccurrences_WithoutTransactions()
    {
        await CreateMonthlyOn31stAsync(requiresApproval: true);
        _clock.Now = Local(2026, 3, 1);

        await _service.ProcessDueRecurringTransactionsAsync();

        _created.Should().BeEmpty();
        var pending = (await _service.GetPendingExecutionsAsync(Owner)).ToList();
        pending.Should().HaveCount(2).And.OnlyContain(e => e.Status == ExecutionStatus.Pending);
        pending[0].RecurringTransaction!.Name.Should().Be("Rent");
    }

    [Test]
    public async Task Approve_CreatesOneTransaction_AndASecondApproveIsRejected()
    {
        await CreateMonthlyOn31stAsync(requiresApproval: true);
        _clock.Now = Local(2026, 2, 1);
        await _service.ProcessDueRecurringTransactionsAsync();
        var executionId = (await _service.GetPendingExecutionsAsync(Owner)).Single().Id;

        var approved = await _service.ApproveExecutionAsync(executionId, new ApproveExecutionDto { ModifiedAmount = 12.34m }, Owner);
        var again = () => _service.ApproveExecutionAsync(executionId, new ApproveExecutionDto(), Owner);

        approved.Status.Should().Be(ExecutionStatus.Executed);
        approved.TransactionId.Should().NotBeNull();
        await again.Should().ThrowAsync<ValidationException>();
        _created.Should().ContainSingle().Which.Dto.Amount.Should().Be(12.34m);
        (await _service.GetPendingExecutionsAsync(Owner)).Should().BeEmpty();
    }

    [Test]
    public async Task Reject_SkipsTheOccurrence_AndCanPauseTheRule()
    {
        var dto = await CreateMonthlyOn31stAsync(requiresApproval: true);
        _clock.Now = Local(2026, 2, 1);
        await _service.ProcessDueRecurringTransactionsAsync();
        var executionId = (await _service.GetPendingExecutionsAsync(Owner)).Single().Id;

        var rejected = await _service.RejectExecutionAsync(executionId,
            new RejectExecutionDto { Reason = "Cancelled subscription", PauseRecurringTransaction = true }, Owner);

        rejected.Status.Should().Be(ExecutionStatus.Cancelled);
        _created.Should().BeEmpty();
        (await _service.GetRecurringTransactionByIdAsync(dto.Id, Owner))!.Status.Should().Be(RecurringTransactionStatus.Paused);
    }

    #endregion

    #region User scoping

    [Test]
    public async Task OtherUsers_CannotReadChangeOrDeleteARule()
    {
        var dto = await CreateMonthlyOn31stAsync();

        (await _service.GetRecurringTransactionByIdAsync(dto.Id, Stranger)).Should().BeNull();
        (await _service.GetUserRecurringTransactionsAsync(Stranger, new RecurringTransactionFilterDto())).Items.Should().BeEmpty();
        (await _service.DeleteRecurringTransactionAsync(dto.Id, Stranger)).Should().BeFalse();
        await FluentActions.Awaiting(() => _service.PauseRecurringTransactionAsync(dto.Id, Stranger))
            .Should().ThrowAsync<EntityNotFoundException>();
        await FluentActions.Awaiting(() => _service.UpdateRecurringTransactionAsync(dto.Id, UpdateFrom(dto), Stranger))
            .Should().ThrowAsync<EntityNotFoundException>();
        await FluentActions.Awaiting(() => _service.GetExecutionHistoryAsync(dto.Id, Stranger))
            .Should().ThrowAsync<EntityNotFoundException>();

        (await _service.GetRecurringTransactionByIdAsync(dto.Id, Owner)).Should().NotBeNull();
    }

    [Test]
    public async Task OtherUsers_CannotApproveOrRejectAnOccurrence()
    {
        await CreateMonthlyOn31stAsync(requiresApproval: true);
        _clock.Now = Local(2026, 2, 1);
        await _service.ProcessDueRecurringTransactionsAsync();
        var executionId = (await _service.GetPendingExecutionsAsync(Owner)).Single().Id;

        (await _service.GetPendingExecutionsAsync(Stranger)).Should().BeEmpty();
        await FluentActions.Awaiting(() => _service.ApproveExecutionAsync(executionId, new ApproveExecutionDto(), Stranger))
            .Should().ThrowAsync<EntityNotFoundException>();
        await FluentActions.Awaiting(() => _service.RejectExecutionAsync(executionId, new RejectExecutionDto { Reason = "x" }, Stranger))
            .Should().ThrowAsync<EntityNotFoundException>();
        _created.Should().BeEmpty();
    }

    [Test]
    public async Task Create_WithAnotherUsersAccountOrCategory_IsRejected()
    {
        var withForeignAccount = NewRule();
        withForeignAccount.AccountId = StrangerAccountId;
        var withForeignCategory = NewRule();
        withForeignCategory.CategoryId = StrangerCategoryId;

        await FluentActions.Awaiting(() => _service.CreateRecurringTransactionAsync(withForeignAccount, Owner))
            .Should().ThrowAsync<ValidationException>();
        await FluentActions.Awaiting(() => _service.CreateRecurringTransactionAsync(withForeignCategory, Owner))
            .Should().ThrowAsync<ValidationException>();
        _db.RecurringTransactions.Should().BeEmpty();
    }

    [Test]
    public async Task Update_ToAnotherUsersAccount_IsRejected()
    {
        var dto = await CreateMonthlyOn31stAsync();
        var update = UpdateFrom(dto);
        update.AccountId = StrangerAccountId;

        await FluentActions.Awaiting(() => _service.UpdateRecurringTransactionAsync(dto.Id, update, Owner))
            .Should().ThrowAsync<ValidationException>();
        (await _db.RecurringTransactions.SingleAsync()).AccountId.Should().Be(OwnerAccountId);
    }

    #endregion

    #region Validation and time zones

    [Test]
    public async Task Create_StoresTheTimeZone_AndPlansTheFirstRunAtLocalMidnight()
    {
        var created = await CreateMonthlyOn31stAsync();

        created.TimeZoneId.Should().Be(Zone);
        created.StartDate.Should().Be(Local(2026, 1, 31));
        created.NextExecutionDate.Should().Be(new DateTimeOffset(2026, 1, 30, 16, 0, 0, TimeSpan.Zero));
    }

    [Test]
    public async Task Create_WithAnUnknownTimeZone_IsRejected()
    {
        var dto = NewRule();
        dto.TimeZoneId = "Mars/Olympus_Mons";

        await FluentActions.Awaiting(() => _service.CreateRecurringTransactionAsync(dto, Owner))
            .Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task Create_WithACategoryOfTheWrongType_IsRejected()
    {
        var dto = NewRule();
        dto.CategoryId = SystemIncomeCategoryId;

        await FluentActions.Awaiting(() => _service.CreateRecurringTransactionAsync(dto, Owner))
            .Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task Update_ChangingThePattern_ReplansFromToday()
    {
        var dto = await CreateMonthlyOn31stAsync();
        _clock.Now = Local(2026, 1, 31).AddHours(2);
        var update = UpdateFrom(dto);
        update.Pattern = RecurrencePattern.Weekly;

        var updated = await _service.UpdateRecurringTransactionAsync(dto.Id, update, Owner);

        updated.Pattern.Should().Be(RecurrencePattern.Weekly);
        updated.NextExecutionDate.Should().Be(Local(2026, 1, 31));
    }

    [Test]
    public async Task Update_ChangingTheTimeZone_KeepsTheCalendarDay_AndDoesNotRepeatToday()
    {
        var dto = await CreateMonthlyOn31stAsync();
        await _service.ProcessDueRecurringTransactionsAsync();
        _created.Should().HaveCount(1);

        var update = UpdateFrom(dto);
        update.TimeZoneId = "UTC";
        var updated = await _service.UpdateRecurringTransactionAsync(dto.Id, update, Owner);
        await _service.ProcessDueRecurringTransactionsAsync();

        updated.StartDate.Should().Be(new DateTimeOffset(2026, 1, 31, 0, 0, 0, TimeSpan.Zero));
        updated.NextExecutionDate.Should().Be(new DateTimeOffset(2026, 2, 28, 0, 0, 0, TimeSpan.Zero));
        _created.Should().HaveCount(1);
    }

    #endregion

    #region Helpers

    private static DateTimeOffset Local(int year, int month, int day)
        => RecurrenceSchedule.StartOfLocalDay(new DateOnly(year, month, day), KualaLumpur);

    private static CreateRecurringTransactionDto NewRule() => new()
    {
        Name = "Rent",
        Amount = 1200m,
        Currency = CurrencyCode.MYR,
        Type = TransactionType.Expense,
        CategoryId = SystemExpenseCategoryId,
        AccountId = OwnerAccountId,
        Pattern = RecurrencePattern.Monthly,
        RecurrenceInterval = 1,
        // What the browser sends for "31 Jan 2026" in Kuala Lumpur.
        StartDate = new DateTimeOffset(2026, 1, 31, 0, 0, 0, TimeSpan.FromHours(8)),
        TimeZoneId = Zone
    };

    private Task<RecurringTransactionDto> CreateMonthlyOn31stAsync(
        decimal amount = 1200m, bool requiresApproval = false, DateTimeOffset? endDate = null)
    {
        var dto = NewRule();
        dto.Amount = amount;
        dto.RequiresApproval = requiresApproval;
        dto.EndDate = endDate;
        return _service.CreateRecurringTransactionAsync(dto, Owner);
    }

    private static UpdateRecurringTransactionDto UpdateFrom(RecurringTransactionDto dto) => new()
    {
        Name = dto.Name,
        Amount = dto.Amount,
        Currency = dto.Currency,
        Type = dto.Type,
        CategoryId = dto.CategoryId,
        AccountId = dto.AccountId,
        Pattern = dto.Pattern,
        RecurrenceInterval = dto.RecurrenceInterval,
        EndDate = dto.EndDate,
        TimeZoneId = dto.TimeZoneId,
        RequiresApproval = dto.RequiresApproval
    };

    private void SeedReferenceData()
    {
        _db.Accounts.AddRange(
            new Account { Id = OwnerAccountId, UserId = Owner, Name = "Owner wallet", Currency = CurrencyCode.MYR },
            new Account { Id = StrangerAccountId, UserId = Stranger, Name = "Stranger wallet", Currency = CurrencyCode.MYR });
        _db.Categories.AddRange(
            new Category { Id = SystemExpenseCategoryId, Name = "Housing", Description = "", Icon = "home", Color = "#000", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = StrangerCategoryId, Name = "Private", Description = "", Icon = "lock", Color = "#000", Type = TransactionType.Expense, UserId = Stranger },
            new Category { Id = SystemIncomeCategoryId, Name = "Salary", Description = "", Icon = "cash", Color = "#000", Type = TransactionType.Income, IsSystem = true });
        _db.SaveChanges();
    }

    private sealed class TestClock : TimeProvider
    {
        public TestClock(DateTimeOffset now) => Now = now;
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
    }

    #endregion
}
