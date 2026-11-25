using System.Reflection;
using AutoFixture;
using FluentAssertions;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.Unit.Mapping;

/// <summary>
/// Guards the hand-written mappers in VoxSpend.Core/Mapping. The "copies every matching property"
/// tests fail when a property is added to both sides but not to the mapper, so a new field
/// can't be silently dropped.
/// </summary>
[TestFixture]
public class MappingTests
{
    private Fixture _fixture = null!;

    [SetUp]
    public void Setup()
    {
        _fixture = new Fixture();
        _fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList().ForEach(b => _fixture.Behaviors.Remove(b));
        _fixture.Behaviors.Add(new OmitOnRecursionBehavior(1));
        _fixture.RepeatCount = 2;

        // Keep object graphs shallow; populate only the navigations the mappers read
        _fixture.Customize<User>(c => c.FromFactory(() => null!).OmitAutoProperties());
        _fixture.Customize<Category>(c => c.Without(x => x.User).Without(x => x.Budgets).Without(x => x.Transactions));
        _fixture.Customize<Account>(c => c.Without(x => x.User).Without(x => x.Transactions));
        _fixture.Customize<Tag>(c => c.Without(x => x.User).Without(x => x.TransactionTags));
        _fixture.Customize<TransactionTag>(c => c.Without(x => x.Transaction));
        _fixture.Customize<Transaction>(c => c.Without(x => x.Account).Do(t => t.Account = new Account { Name = "Main" }));
        _fixture.Customize<Budget>(c => c.Without(x => x.User));
        _fixture.Customize<RecurringTransaction>(c => c.Without(x => x.Executions).Without(x => x.Account)
            .Do(r => r.Account = new Account { Name = "Main" }));
        _fixture.Customize<RecurringTransactionExecution>(c => c.Without(x => x.RecurringTransaction).Without(x => x.Transaction));

        // DTOs carry [Range] on money fields, which AutoFixture can't satisfy for decimals by default
        decimal Money() => Random.Shared.Next(1, 999_999) / 100m;
        _fixture.Customize<CreateAccountDto>(c => c.With(x => x.Balance, Money));
        _fixture.Customize<UpdateAccountDto>(c => c.With(x => x.Balance, Money));
        _fixture.Customize<CreateBudgetDto>(c => c.With(x => x.Amount, Money));
        _fixture.Customize<UpdateBudgetDto>(c => c.With(x => x.Amount, Money));
        _fixture.Customize<CreateTransactionDto>(c => c.With(x => x.Amount, Money));
        _fixture.Customize<CreateRecurringTransactionDto>(c => c.With(x => x.Amount, Money));
        _fixture.Customize<UpdateRecurringTransactionDto>(c => c.With(x => x.Amount, Money));
    }

    /// <summary>
    /// Asserts each scalar property on <paramref name="target"/> equals the same-named property on
    /// <paramref name="source"/> (enums may be compared to their string form), except <paramref name="except"/>.
    /// </summary>
    private static void AssertCopiesMatchingProperties(object source, object target, params string[] except)
    {
        var sourceProps = source.GetType().GetProperties().ToDictionary(p => p.Name);
        var checkedCount = 0;

        foreach (var targetProp in target.GetType().GetProperties())
        {
            if (except.Contains(targetProp.Name) || !IsScalar(targetProp.PropertyType)) continue;
            if (!sourceProps.TryGetValue(targetProp.Name, out var sourceProp) || !IsScalar(sourceProp.PropertyType)) continue;

            var expected = sourceProp.GetValue(source);
            var actual = targetProp.GetValue(target);
            if (targetProp.PropertyType == typeof(string) && expected is Enum) expected = expected.ToString();

            actual.Should().Be(expected, $"{target.GetType().Name}.{targetProp.Name} should be copied from {source.GetType().Name}");
            checkedCount++;
        }

        checkedCount.Should().BeGreaterThan(0);
    }

    private static bool IsScalar(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t == typeof(Guid)
               || t == typeof(DateTime) || t == typeof(DateTimeOffset);
    }

    // ---------- Entity -> DTO ----------

    [Test]
    public void AccountToDto_CopiesEveryMatchingProperty()
    {
        var account = _fixture.Create<Account>();
        AssertCopiesMatchingProperties(account, account.ToDto());
    }

    [Test]
    public void AccountToDtoWithStats_ComputesStatistics()
    {
        var account = _fixture.Create<Account>();
        var now = DateTimeOffset.UtcNow;
        account.Transactions = new List<Transaction>
        {
            new() { Description = "salary", Amount = 1000m, Type = TransactionType.Income, TransactionDate = now.AddDays(-3) },
            new() { Description = "food", Amount = 25.50m, Type = TransactionType.Expense, TransactionDate = now.AddDays(-1) },
            new() { Description = "rent", Amount = 500m, Type = TransactionType.Expense, TransactionDate = now.AddDays(-2) },
            new() { Description = "move", Amount = 50m, Type = TransactionType.TransferOut, TransactionDate = now.AddDays(-5) }
        };

        var dto = account.ToDtoWithStats();

        AssertCopiesMatchingProperties(account, dto);
        dto.TransactionCount.Should().Be(4);
        dto.TotalIncome.Should().Be(1000m);
        dto.TotalExpenses.Should().Be(525.50m);
        dto.LastTransactionDate.Should().Be(now.AddDays(-1));
    }

    [Test]
    public void AccountToDtoWithStats_NoTransactions_HasNoLastTransactionDate()
    {
        var dto = _fixture.Create<Account>().ToDtoWithStats();

        dto.TransactionCount.Should().Be(0);
        dto.LastTransactionDate.Should().BeNull();
    }

    [Test]
    public void BudgetToDto_CopiesEveryMatchingPropertyAndCategoryDetails()
    {
        var budget = _fixture.Create<Budget>();
        var dto = budget.ToDto();

        AssertCopiesMatchingProperties(budget, dto);
        dto.CategoryName.Should().Be(budget.Category!.Name);
        dto.CategoryIcon.Should().Be(budget.Category.Icon);
        dto.CategoryColor.Should().Be(budget.Category.Color);
        dto.SpentAmount.Should().Be(0, "spending is calculated by BudgetService");
    }

    [Test]
    public void BudgetToDto_WithoutCategory_LeavesCategoryDetailsNull()
    {
        var budget = _fixture.Create<Budget>();
        budget.Category = null;

        var dto = budget.ToDto();

        dto.CategoryName.Should().BeNull();
        dto.CategoryIcon.Should().BeNull();
    }

    [Test]
    public void CategoryToDto_CopiesEveryMatchingPropertyAndCountsTransactions()
    {
        var category = _fixture.Create<Category>();
        category.Transactions = new List<Transaction> { new() { Description = "a" }, new() { Description = "b" } };

        var dto = category.ToDto();

        AssertCopiesMatchingProperties(category, dto);
        dto.TransactionCount.Should().Be(2);
    }

    [Test]
    public void TagToDto_CopiesEveryMatchingProperty()
    {
        var tag = _fixture.Create<Tag>();
        AssertCopiesMatchingProperties(tag, tag.ToDto());
    }

    [Test]
    public void TransactionToDto_CopiesEveryMatchingPropertyNavigationsAndTags()
    {
        var transaction = _fixture.Create<Transaction>();

        var dto = transaction.ToDto();

        AssertCopiesMatchingProperties(transaction, dto);
        dto.CategoryName.Should().Be(transaction.Category.Name);
        dto.CategoryIcon.Should().Be(transaction.Category.Icon);
        dto.CategoryColor.Should().Be(transaction.Category.Color);
        dto.CategorySymbol.Should().Be(transaction.Category.Symbol);
        dto.AccountName.Should().Be("Main");
        dto.Tags.Select(t => t.Id).Should().Equal(transaction.TransactionTags.Select(tt => tt.Tag.Id));
    }

    [Test]
    public void TransactionToDto_WithoutNavigationsLoaded_UsesEmptyValues()
    {
        var transaction = _fixture.Create<Transaction>();
        transaction.Category = null!;
        transaction.Account = null!;
        transaction.TransactionTags = new List<TransactionTag> { new() { Tag = null! } };

        var dto = transaction.ToDto();

        dto.CategoryName.Should().BeEmpty();
        dto.AccountName.Should().BeNull();
        dto.Tags.Should().BeEmpty();
    }

    [Test]
    public void RecurringTransactionToDto_CopiesEveryMatchingProperty()
    {
        var recurring = _fixture.Create<RecurringTransaction>();

        var dto = recurring.ToDto();

        AssertCopiesMatchingProperties(recurring, dto);
        dto.CategoryName.Should().Be(recurring.Category.Name);
        dto.AccountName.Should().Be("Main");
    }

    [Test]
    public void RecurringExecutionToDto_CopiesEveryMatchingPropertyWithoutNavigations()
    {
        var execution = _fixture.Create<RecurringTransactionExecution>();

        var dto = execution.ToDto();

        AssertCopiesMatchingProperties(execution, dto);
        dto.RecurringTransaction.Should().BeNull();
        dto.Transaction.Should().BeNull();
    }

    // ---------- DTO -> new entity ----------

    [Test]
    public void CreateAccountDtoToEntity_CopiesEveryMatchingProperty()
    {
        var dto = _fixture.Create<CreateAccountDto>();
        var account = dto.ToEntity();

        AssertCopiesMatchingProperties(dto, account);
        account.Id.Should().Be(0);
        account.UserId.Should().BeEmpty();
    }

    [Test]
    public void CreateBudgetDtoToEntity_CopiesEveryMatchingProperty()
    {
        var dto = _fixture.Create<CreateBudgetDto>();
        var budget = dto.ToEntity();

        AssertCopiesMatchingProperties(dto, budget);
        budget.IsActive.Should().BeTrue();
    }

    [Test]
    public void CategoryDtoToEntity_NeverTrustsIdOrSystemFlag()
    {
        var dto = _fixture.Create<CategoryDto>();
        dto.IsSystem = true;

        var category = dto.ToEntity();

        AssertCopiesMatchingProperties(dto, category, nameof(Category.Id), nameof(Category.IsSystem));
        category.Id.Should().Be(0);
        category.IsSystem.Should().BeFalse();
        category.UserId.Should().BeNull();
    }

    [Test]
    public void CreateTagDtoToEntity_CopiesEveryMatchingProperty()
    {
        var dto = _fixture.Create<CreateTagDto>();
        AssertCopiesMatchingProperties(dto, dto.ToEntity());
    }

    [Test]
    public void CreateTransactionDtoToEntity_CopiesEveryMatchingPropertyAndNormalisesDate()
    {
        var dto = _fixture.Create<CreateTransactionDto>();
        dto.Date = new DateTimeOffset(2026, 3, 1, 9, 30, 0, TimeSpan.FromHours(8));

        var transaction = dto.ToEntity();

        AssertCopiesMatchingProperties(dto, transaction);
        transaction.TransactionDate.Should().Be(dto.Date);
        transaction.TransactionDate.Offset.Should().Be(TimeSpan.Zero);
        transaction.UserId.Should().BeEmpty();
    }

    [TestCase(true, RecurringTransactionStatus.Active)]
    [TestCase(false, RecurringTransactionStatus.Paused)]
    public void CreateRecurringDtoToEntity_CopiesEveryMatchingPropertyAndDerivesStatus(bool enabled, RecurringTransactionStatus expected)
    {
        var dto = _fixture.Create<CreateRecurringTransactionDto>();
        dto.IsEnabled = enabled;

        var recurring = dto.ToEntity();

        AssertCopiesMatchingProperties(dto, recurring, nameof(RecurringTransaction.StartDate));
        recurring.StartDate.Should().Be(dto.StartDate);
        recurring.StartDate.Offset.Should().Be(TimeSpan.Zero);
        recurring.Status.Should().Be(expected);
        recurring.ExecutionCount.Should().Be(0);
    }

    // ---------- DTO applied to existing entity ----------

    [Test]
    public void UpdateAccountDtoApplyTo_CopiesEditableFieldsAndKeepsIdentity()
    {
        var account = _fixture.Create<Account>();
        var (id, userId, createdAt) = (account.Id, account.UserId, account.CreatedAt);
        var dto = _fixture.Create<UpdateAccountDto>();

        dto.ApplyTo(account);

        AssertCopiesMatchingProperties(dto, account);
        (account.Id, account.UserId, account.CreatedAt).Should().Be((id, userId, createdAt));
    }

    [Test]
    public void UpdateBudgetDtoApplyTo_CopiesEditableFieldsAndKeepsIdentity()
    {
        var budget = _fixture.Create<Budget>();
        var (id, userId) = (budget.Id, budget.UserId);
        var dto = _fixture.Create<UpdateBudgetDto>();

        dto.ApplyTo(budget);

        AssertCopiesMatchingProperties(dto, budget);
        (budget.Id, budget.UserId).Should().Be((id, userId));
    }

    [Test]
    public void UpdateRecurringDtoApplyTo_KeepsScheduleBookkeepingAndIgnoresClientStatus()
    {
        var recurring = _fixture.Create<RecurringTransaction>();
        var (id, userId, start, last, next, count) = (recurring.Id, recurring.UserId, recurring.StartDate,
            recurring.LastExecutedDate, recurring.NextExecutionDate, recurring.ExecutionCount);
        var dto = _fixture.Create<UpdateRecurringTransactionDto>();
        dto.IsEnabled = false;
        dto.Status = RecurringTransactionStatus.Active;

        dto.ApplyTo(recurring);

        AssertCopiesMatchingProperties(dto, recurring, nameof(RecurringTransaction.Status));
        recurring.Status.Should().Be(RecurringTransactionStatus.Paused, "status follows IsEnabled");
        (recurring.Id, recurring.UserId, recurring.StartDate, recurring.LastExecutedDate, recurring.NextExecutionDate, recurring.ExecutionCount)
            .Should().Be((id, userId, start, last, next, count));
    }
}
