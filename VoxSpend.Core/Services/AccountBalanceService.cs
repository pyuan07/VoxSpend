using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services;

public class AccountBalanceService : IAccountBalanceService
{
    private readonly IAccountService _accountService;

    public AccountBalanceService(IAccountService accountService)
    {
        _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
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

    public decimal ResolveBalanceAmount(decimal? originalAmount, decimal transactionAmount)
        => originalAmount ?? transactionAmount;

    public async Task ApplyTransactionAsync(int accountId, decimal amount, TransactionType transactionType, Guid userId)
    {
        var account = await _accountService.GetAccountByIdAsync(accountId, userId)
            ?? throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");

        var balanceChange = SignedEffect(amount, transactionType);
        await _accountService.UpdateAccountBalanceAsync(accountId, account.Balance + balanceChange, userId);
    }

    public async Task ReverseTransactionAsync(int accountId, decimal amount, TransactionType transactionType, Guid userId)
    {
        var account = await _accountService.GetAccountByIdAsync(accountId, userId)
            ?? throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");

        var reverseChange = -SignedEffect(amount, transactionType);
        await _accountService.UpdateAccountBalanceAsync(accountId, account.Balance + reverseChange, userId);
    }
}
