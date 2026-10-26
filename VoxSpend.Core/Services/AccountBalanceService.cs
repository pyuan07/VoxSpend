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

    public decimal ResolveBalanceAmount(decimal? originalAmount, decimal transactionAmount)
        => originalAmount ?? transactionAmount;

    public async Task ApplyTransactionAsync(int accountId, decimal amount, TransactionType transactionType, Guid userId)
    {
        var account = await _accountService.GetAccountByIdAsync(accountId, userId)
            ?? throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");

        decimal balanceChange = transactionType == TransactionType.Expense ? -amount : amount;
        await _accountService.UpdateAccountBalanceAsync(accountId, account.Balance + balanceChange, userId);
    }

    public async Task ReverseTransactionAsync(int accountId, decimal amount, TransactionType transactionType, Guid userId)
    {
        var account = await _accountService.GetAccountByIdAsync(accountId, userId)
            ?? throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");

        decimal reverseChange = transactionType == TransactionType.Expense ? amount : -amount;
        await _accountService.UpdateAccountBalanceAsync(accountId, account.Balance + reverseChange, userId);
    }
}
