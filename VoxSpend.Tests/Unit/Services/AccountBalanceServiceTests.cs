using FluentAssertions;
using Moq;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: every transaction moves an account balance in the right direction,
/// and reversing (edit/delete) exactly undoes it.
/// </summary>
[TestFixture]
public class AccountBalanceServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<IAccountService> _accountService = null!;
    private AccountBalanceService _service = null!;
    private decimal? _savedBalance;

    [SetUp]
    public void Setup()
    {
        _savedBalance = null;
        _accountService = new Mock<IAccountService>();
        _accountService.Setup(x => x.GetAccountByIdAsync(1, _userId))
            .ReturnsAsync(new Account { Id = 1, UserId = _userId, Name = "Wallet", Balance = 100m });
        _accountService.Setup(x => x.UpdateAccountBalanceAsync(1, It.IsAny<decimal>(), _userId))
            .Callback<int, decimal, Guid>((_, balance, _) => _savedBalance = balance)
            .Returns(Task.CompletedTask);
        _service = new AccountBalanceService(_accountService.Object);
    }

    [TestCase(TransactionType.Expense, 70)]
    [TestCase(TransactionType.TransferOut, 70)]
    [TestCase(TransactionType.Income, 130)]
    [TestCase(TransactionType.TransferIn, 130)]
    public async Task Apply_MovesBalanceByType(TransactionType type, decimal expected)
    {
        await _service.ApplyTransactionAsync(1, 30m, type, _userId);

        _savedBalance.Should().Be(expected);
    }

    [TestCase(TransactionType.Expense, 130)]
    [TestCase(TransactionType.TransferOut, 130)] // regression: used to subtract again
    [TestCase(TransactionType.Income, 70)]
    [TestCase(TransactionType.TransferIn, 70)]   // regression: used to add again
    public async Task Reverse_UndoesApply(TransactionType type, decimal expected)
    {
        await _service.ReverseTransactionAsync(1, 30m, type, _userId);

        _savedBalance.Should().Be(expected);
    }

    [Test]
    public async Task EnsureAccountAccessible_OtherUsersAccount_Throws()
    {
        var act = () => _service.EnsureAccountAccessibleAsync(99, _userId);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public void ResolveBalanceAmount_PrefersOriginalAmount()
    {
        _service.ResolveBalanceAmount(12.5m, 50m).Should().Be(12.5m);
        _service.ResolveBalanceAmount(null, 50m).Should().Be(50m);
    }
}
