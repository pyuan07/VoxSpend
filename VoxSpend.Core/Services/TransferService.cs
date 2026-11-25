using Microsoft.Extensions.Logging;
using System.Linq;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Service for handling account transfers with currency conversion
    /// </summary>
    public class TransferService : ITransferService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly ITransactionRepository _transactionRepository;
        private readonly ICurrencyRateService _currencyRateService;
        private readonly ICategoryService _categoryService;
        private readonly ILogger<TransferService> _logger;

        public TransferService(
            IAccountRepository accountRepository,
            ITransactionRepository transactionRepository,
            ICurrencyRateService currencyRateService,
            ICategoryService categoryService,
            ILogger<TransferService> logger)
        {
            _accountRepository = accountRepository;
            _transactionRepository = transactionRepository;
            _currencyRateService = currencyRateService;
            _categoryService = categoryService;
            _logger = logger;
        }

        public async Task<TransferPreview> GetTransferPreviewAsync(TransferRequest request)
        {
            try
            {
                var fromAccount = await _accountRepository.GetByIdAsync(request.FromAccountId);
                var toAccount = await _accountRepository.GetByIdAsync(request.ToAccountId);

                if (fromAccount == null || toAccount == null)
                    throw new ArgumentException("Invalid account IDs provided");

                // For now, skip UserId validation since it might not be set in frontend requests
                // This should be handled by authentication middleware
                
                // Determine the amount to transfer (use specific amount for regular transfers)
                var transferAmount = request.Amount ?? fromAccount.Balance;
                if (transferAmount <= 0)
                    throw new ArgumentException("Transfer amount must be greater than zero");

                var requiresConversion = fromAccount.Currency != toAccount.Currency;
                var exchangeRate = 1.0m;
                var convertedBalance = transferAmount;
                var isDefaultRate = true;
                var rateLastUpdated = DateTimeOffset.UtcNow;

                if (requiresConversion)
                {
                    if (request.CustomExchangeRate.HasValue)
                    {
                        if (request.CustomExchangeRate.Value <= 0)
                            throw new ArgumentException("Exchange rate must be greater than zero");
                        exchangeRate = request.CustomExchangeRate.Value;
                        isDefaultRate = false;
                    }
                    else
                    {
                        var defaultRate = await _currencyRateService.GetExchangeRateAsync(fromAccount.Currency.ToString(), toAccount.Currency.ToString());
                        if (defaultRate.HasValue)
                        {
                            exchangeRate = defaultRate.Value;
                            rateLastUpdated = DateTimeOffset.UtcNow.AddHours(-12); // Approximate last update
                        }
                        else
                        {
                            // No rate available, but we can still proceed - user must provide custom rate
                            exchangeRate = 1.0m;
                            _logger.LogWarning("No exchange rate available for {FromCurrency} to {ToCurrency}", 
                                fromAccount.Currency, toAccount.Currency);
                        }
                    }

                    convertedBalance = Math.Round(transferAmount * exchangeRate, 2);
                }

                return new TransferPreview
                {
                    FromAccount = fromAccount,
                    ToAccount = toAccount,
                    TransactionCount = 0, // Not applicable for amount-based transfers
                    FromBalance = transferAmount, // The specific amount being transferred
                    FromCurrency = fromAccount.Currency.ToString(),
                    ConvertedBalance = convertedBalance,
                    ToCurrency = toAccount.Currency.ToString(),
                    ExchangeRate = exchangeRate,
                    RequiresCurrencyConversion = requiresConversion,
                    IsDefaultRate = isDefaultRate,
                    RateLastUpdated = rateLastUpdated
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating transfer preview for user {UserId}", request.UserId);
                throw;
            }
        }

        public async Task<TransferResult> TransferTransactionsAsync(TransferRequest request)
        {
            try
            {
                var fromAccount = await _accountRepository.GetByIdAsync(request.FromAccountId);
                var toAccount = await _accountRepository.GetByIdAsync(request.ToAccountId);

                if (fromAccount == null || toAccount == null)
                    throw new ArgumentException("Invalid account IDs provided");

                if (fromAccount.UserId != request.UserId || toAccount.UserId != request.UserId)
                    throw new UnauthorizedAccessException("You can only transfer between your own accounts");

                if (fromAccount.Id == toAccount.Id)
                    throw new ArgumentException("Cannot transfer to the same account");

                decimal transferAmount;
                if (request.Amount.HasValue && request.Amount.Value > 0)
                {
                    transferAmount = request.Amount.Value;
                }
                else if (request.TransferBalance)
                {
                    transferAmount = fromAccount.Balance;
                    if (transferAmount <= 0)
                        throw new InvalidOperationException("No balance to transfer");
                }
                else
                {
                    throw new ArgumentException("Either Amount or TransferBalance must be specified");
                }

                var exchangeRate = await ResolveExchangeRateAsync(fromAccount, toAccount, request.CustomExchangeRate);
                return await ExecuteTransferAsync(fromAccount, toAccount, transferAmount, exchangeRate,
                    request.Description, request.TransferDate, request.UserId, allowOverdraft: false);
            }
            catch (Exception ex) when (IsBusinessRuleViolation(ex))
            {
                // Expected refusals (bad input, not your account, insufficient funds): safe to show.
                // Anything else propagates and is logged/sanitised by the API's exception handling.
                _logger.LogInformation("Transfer refused for user {UserId}: {Reason}", request.UserId, ex.Message);
                return new TransferResult { Success = false, Message = ex.Message };
            }
        }

        /// <summary>
        /// Moves money and writes both legs in one database transaction. Balances change atomically in SQL:
        /// the debit is conditional on sufficient funds (unless <paramref name="allowOverdraft"/>), so two
        /// concurrent transfers cannot both spend the same money.
        /// </summary>
        private async Task<TransferResult> ExecuteTransferAsync(
            Account fromAccount,
            Account toAccount,
            decimal transferAmount,
            decimal? exchangeRate,
            string? description,
            DateTimeOffset? requestedDate,
            Guid userId,
            bool allowOverdraft)
        {
            var requiresConversion = exchangeRate.HasValue;
            var convertedAmount = requiresConversion ? Math.Round(transferAmount * exchangeRate!.Value, 2) : transferAmount;

            var transferPairId = Guid.NewGuid();
            var day = requestedDate ?? DateTimeOffset.UtcNow;
            var transferDate = new DateTimeOffset(day.Year, day.Month, day.Day, 12, 0, 0, TimeSpan.Zero);
            var categoryId = await GetTransferCategoryIdAsync();
            var suffix = string.IsNullOrEmpty(description) ? "" : $": {description}";

            var outgoingTransaction = new Transaction
            {
                UserId = userId,
                AccountId = fromAccount.Id,
                Amount = transferAmount,
                Currency = fromAccount.Currency,
                Type = TransactionType.TransferOut,
                TransactionDate = transferDate,
                Description = $"Transfer to {toAccount.Name}{suffix}",
                CategoryId = categoryId,
                TransferPairId = transferPairId,
                ExchangeRate = exchangeRate,
                OriginalAmount = requiresConversion ? transferAmount : null,
                OriginalCurrency = requiresConversion ? fromAccount.Currency : null,
                CreatedAt = transferDate,
                UpdatedAt = transferDate
            };

            var incomingTransaction = new Transaction
            {
                UserId = userId,
                AccountId = toAccount.Id,
                Amount = convertedAmount,
                Currency = toAccount.Currency,
                Type = TransactionType.TransferIn,
                TransactionDate = transferDate,
                Description = $"Transfer from {fromAccount.Name}{suffix}",
                CategoryId = categoryId,
                TransferPairId = transferPairId,
                ExchangeRate = exchangeRate,
                OriginalAmount = requiresConversion ? transferAmount : null,
                OriginalCurrency = requiresConversion ? fromAccount.Currency : null,
                CreatedAt = transferDate,
                UpdatedAt = transferDate
            };

            await _transactionRepository.ExecuteInTransactionAsync(async () =>
            {
                if (allowOverdraft)
                {
                    await _accountRepository.AdjustBalanceAsync(fromAccount.Id, -transferAmount);
                }
                else if (!await _accountRepository.TryDebitAsync(fromAccount.Id, transferAmount))
                {
                    throw new InvalidOperationException($"Insufficient balance in {fromAccount.Name}");
                }

                await _accountRepository.AdjustBalanceAsync(toAccount.Id, convertedAmount);
                await _transactionRepository.AddRangeAsync(new[] { outgoingTransaction, incomingTransaction });
                return true;
            });

            _logger.LogInformation("Transferred {Amount} {FromCurrency} from account {FromId} to account {ToId} ({ConvertedAmount} {ToCurrency})",
                transferAmount, fromAccount.Currency, fromAccount.Id, toAccount.Id, convertedAmount, toAccount.Currency);

            return new TransferResult
            {
                Success = true,
                Message = "Transfer completed successfully",
                BalanceTransferred = transferAmount,
                ConvertedBalance = convertedAmount,
                ExchangeRateUsed = exchangeRate
            };
        }

        /// <summary>Null when both accounts share a currency.</summary>
        private async Task<decimal?> ResolveExchangeRateAsync(Account fromAccount, Account toAccount, decimal? customRate)
        {
            if (fromAccount.Currency == toAccount.Currency)
                return null;

            if (customRate.HasValue)
            {
                if (customRate.Value <= 0)
                    throw new ArgumentException("Exchange rate must be greater than zero");
                return customRate.Value;
            }

            return await _currencyRateService.GetExchangeRateAsync(fromAccount.Currency.ToString(), toAccount.Currency.ToString())
                ?? throw new InvalidOperationException($"Exchange rate not available for {fromAccount.Currency} to {toAccount.Currency}");
        }

        private static bool IsBusinessRuleViolation(Exception ex) =>
            ex is ArgumentException or InvalidOperationException or UnauthorizedAccessException or DomainException;

        /// <summary>
        /// Settles the account's balance into <paramref name="transferToAccountId"/>, then deactivates it (kept for audit),
        /// all in one database transaction:
        /// positive balance moves to the target; zero needs no transfer; a negative balance (e.g. card debt)
        /// is paid off from the target, which may go negative itself because the debt still exists.
        /// </summary>
        public async Task<TransferResult> DeleteAccountWithTransferAsync(int accountId, int transferToAccountId, Guid userId)
        {
            try
            {
                var account = await GetAccountAsync(accountId, userId)
                    ?? throw new ArgumentException("Account not found");
                var target = await GetAccountAsync(transferToAccountId, userId)
                    ?? throw new ArgumentException("Target account not found");
                if (account.Id == target.Id)
                    throw new ArgumentException("Cannot transfer to the same account that is being deleted");

                return await _transactionRepository.ExecuteInTransactionAsync(async () =>
                {
                    var result = new TransferResult { Success = true, Message = "Account deleted" };
                    const string reason = "Account deletion transfer";

                    if (account.Balance > 0)
                    {
                        var rate = await ResolveExchangeRateAsync(account, target, null);
                        result = await ExecuteTransferAsync(account, target, account.Balance, rate, reason, null, userId, allowOverdraft: false);
                    }
                    else if (account.Balance < 0)
                    {
                        var debt = -account.Balance;
                        var marketRate = await ResolveExchangeRateAsync(target, account, null);

                        // Pick the source amount (target currency) and a rate that converts to exactly the debt,
                        // so the deleted account lands on 0.00 despite rounding.
                        var fromAmount = marketRate.HasValue ? Math.Max(0.01m, Math.Round(debt / marketRate.Value, 2)) : debt;
                        decimal? exactRate = marketRate.HasValue ? debt / fromAmount : null;

                        result = await ExecuteTransferAsync(target, account, fromAmount, exactRate, reason, null, userId, allowOverdraft: true);
                    }

                    account.IsActive = false;
                    account.IsDefault = false;
                    account.UpdatedAt = DateTimeOffset.UtcNow;
                    await _accountRepository.UpdateAsync(account);
                    return result;
                });
            }
            catch (Exception ex) when (IsBusinessRuleViolation(ex))
            {
                _logger.LogInformation("Account deletion refused for user {UserId}: {Reason}", userId, ex.Message);
                return new TransferResult { Success = false, Message = ex.Message };
            }
        }

        public async Task<IReadOnlyList<Account>> GetAvailableAccountsForTransferAsync(int sourceAccountId, Guid userId)
        {
            var allAccounts = await _accountRepository.GetActiveAccountsAsync(userId);
            return allAccounts.Where(a => a.Id != sourceAccountId).ToList();
        }

        public async Task<IReadOnlyList<TransferSummary>> GetTransferHistoryAsync(Guid userId)
        {
            var transferGroups = await _transactionRepository.GetTransferTransactionsGroupedAsync(userId);
            
            var transferSummaries = transferGroups.Select(CreateTransferSummary).ToList();
            return transferSummaries;
        }

        private static TransferSummary CreateTransferSummary(IGrouping<Guid?, Transaction> transferGroup)
        {
            var outgoingTransaction = transferGroup.FirstOrDefault(t => t.Type == TransactionType.TransferOut);
            var incomingTransaction = transferGroup.FirstOrDefault(t => t.Type == TransactionType.TransferIn);

            return new TransferSummary
            {
                TransferPairId = transferGroup.Key,
                TransferDate = transferGroup.Min(t => t.CreatedAt),
                FromAmount = outgoingTransaction?.Amount ?? 0,
                ToAmount = incomingTransaction?.Amount ?? 0,
                FromCurrency = outgoingTransaction?.Currency ?? CurrencyCode.USD,
                ToCurrency = incomingTransaction?.Currency ?? CurrencyCode.USD,
                ExchangeRate = transferGroup.FirstOrDefault()?.ExchangeRate,
                Description = transferGroup.FirstOrDefault()?.Description
            };
        }

        public async Task<Account?> GetAccountAsync(int accountId, Guid userId)
        {
            var account = await _accountRepository.GetByIdAsync(accountId);
            if (account?.UserId != userId)
                return null;
            return account;
        }

        private async Task<int> GetTransferCategoryIdAsync()
        {
            // Shared system "Transfer" category (created once, visible to every user)
            var template = new CategoryDto
            {
                Name = "Transfer", // Note: This will be localized in the frontend
                Description = "Money transfers between accounts",
                Color = "#6366F1", // Indigo color
                Icon = "↔️"
            };

            var transferCategory = await _categoryService.GetOrCreateSystemCategoryAsync(template);
            return transferCategory.Id;
        }
    }
}