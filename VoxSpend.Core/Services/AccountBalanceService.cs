using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services;

public class AccountBalanceService : IAccountBalanceService
{
    private readonly IAccountService _accountService;
    private readonly IAccountRepository _accountRepository;

    public AccountBalanceService(IAccountService accountService, IAccountRepository accountRepository)
    {
        _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));
    }

    public async Task EnsureAccountAccessibleAsync(int accountId, Guid userId)
    {
        _ = await _accountService.GetAccountByIdAsync(accountId, userId)
            ?? throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");
    }

    /// <summary>
    /// Money leaving the account (Expense, TransferOut) is negative; money entering (Income, TransferIn) is positive.
    /// </summary>
    internal static decimal SignedEffect(decimal amount, TransactionType transactionType) => transactionType switch
    {
        TransactionType.Expense or TransactionType.TransferOut => -amount,
        TransactionType.Income or TransactionType.TransferIn => amount,
        _ => throw new ArgumentOutOfRangeException(nameof(transactionType), transactionType, "Unknown transaction type")
    };

    public Task ApplyTransactionAsync(int accountId, MoneyAmounts amounts, TransactionType transactionType, Guid userId)
        => AdjustAsync(accountId, amounts, transactionType, userId, reverse: false);

    public Task ReverseTransactionAsync(int accountId, MoneyAmounts amounts, TransactionType transactionType, Guid userId)
        => AdjustAsync(accountId, amounts, transactionType, userId, reverse: true);

    private async Task AdjustAsync(int accountId, MoneyAmounts amounts, TransactionType transactionType, Guid userId, bool reverse)
    {
        var account = await _accountService.GetAccountByIdAsync(accountId, userId)
            ?? throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");

        var change = SignedEffect(amounts.In(account.Currency), transactionType);
        await _accountRepository.AdjustBalanceAsync(accountId, reverse ? -change : change);
    }
}
