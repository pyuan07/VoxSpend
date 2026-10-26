using Microsoft.Extensions.Logging;
using System.Linq;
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

                // Determine transfer amount
                decimal transferAmount;
                if (request.Amount.HasValue && request.Amount.Value > 0)
                {
                    // Amount-based transfer (normal transfer)
                    transferAmount = request.Amount.Value;
                    
                    // Check if source account has sufficient balance
                    if (fromAccount.Balance < transferAmount)
                        throw new InvalidOperationException($"Insufficient balance. Available: {fromAccount.Balance}, Requested: {transferAmount}");
                }
                else if (request.TransferBalance == true)
                {
                    // Full balance transfer (for delete operations)
                    transferAmount = fromAccount.Balance;
                    if (transferAmount <= 0)
                        throw new InvalidOperationException("No balance to transfer");
                }
                else
                {
                    throw new ArgumentException("Either Amount or TransferBalance must be specified");
                }

                // Calculate conversion if needed
                var requiresConversion = fromAccount.Currency != toAccount.Currency;
                var exchangeRate = 1.0m;
                var convertedAmount = transferAmount;

                if (requiresConversion)
                {
                    if (request.CustomExchangeRate.HasValue)
                    {
                        if (request.CustomExchangeRate.Value <= 0)
                            throw new ArgumentException("Exchange rate must be greater than zero");
                        exchangeRate = request.CustomExchangeRate.Value;
                    }
                    else
                    {
                        var defaultRate = await _currencyRateService.GetExchangeRateAsync(
                            fromAccount.Currency.ToString(), toAccount.Currency.ToString());
                        if (!defaultRate.HasValue)
                            throw new InvalidOperationException($"Exchange rate not available for {fromAccount.Currency} to {toAccount.Currency}");
                        exchangeRate = defaultRate.Value;
                    }
                    convertedAmount = Math.Round(transferAmount * exchangeRate, 2);
                }

                // Create transfer pair ID to link transactions
                var transferPairId = Guid.NewGuid();
                
                // Use provided transfer date or current UTC business date
                DateTimeOffset transferDate;
                if (request.TransferDate.HasValue)
                {
                    var userDate = request.TransferDate.Value;
                    transferDate = new DateTimeOffset(userDate.Year, userDate.Month, userDate.Day, 12, 0, 0, TimeSpan.Zero);
                }
                else
                {
                    // Fallback to current UTC business date
                    var now = DateTimeOffset.UtcNow;
                    transferDate = new DateTimeOffset(now.Year, now.Month, now.Day, 12, 0, 0, TimeSpan.Zero);
                }

                // Create outgoing transaction (from source account)
                var outgoingTransaction = new Transaction
                {
                    UserId = request.UserId,
                    AccountId = request.FromAccountId,
                    Amount = transferAmount,
                    Currency = fromAccount.Currency,
                    Type = VoxSpend.Data.Enums.TransactionType.TransferOut,
                    TransactionDate = transferDate,
                    Description = $"Transfer to {toAccount.Name}" + (string.IsNullOrEmpty(request.Description) ? "" : $": {request.Description}"),
                    CategoryId = await GetTransferCategoryIdAsync(),
                    TransferPairId = transferPairId,
                    ExchangeRate = requiresConversion ? exchangeRate : null,
                    OriginalAmount = requiresConversion ? transferAmount : null,
                    OriginalCurrency = requiresConversion ? fromAccount.Currency : null,
                    CreatedAt = transferDate,
                    UpdatedAt = transferDate
                };

                // Create incoming transaction (to destination account)  
                var incomingTransaction = new Transaction
                {
                    UserId = request.UserId,
                    AccountId = request.ToAccountId,
                    Amount = convertedAmount,
                    Currency = toAccount.Currency,
                    Type = VoxSpend.Data.Enums.TransactionType.TransferIn,
                    TransactionDate = transferDate,
                    Description = $"Transfer from {fromAccount.Name}" + (string.IsNullOrEmpty(request.Description) ? "" : $": {request.Description}"),
                    CategoryId = await GetTransferCategoryIdAsync(),
                    TransferPairId = transferPairId,
                    ExchangeRate = requiresConversion ? exchangeRate : null,
                    OriginalAmount = requiresConversion ? transferAmount : null,
                    OriginalCurrency = requiresConversion ? fromAccount.Currency : null,
                    CreatedAt = transferDate,
                    UpdatedAt = transferDate
                };

                // Update account balances with audit timestamp
                var accountUpdateTimestamp = DateTimeOffset.UtcNow;
                // Both balances and both transaction rows commit together or not at all
                await _transactionRepository.ExecuteInTransactionAsync(async () =>
                {
                    fromAccount.Balance -= transferAmount;
                    fromAccount.UpdatedAt = accountUpdateTimestamp;
                
                    toAccount.Balance += convertedAmount;
                    toAccount.UpdatedAt = accountUpdateTimestamp;

                    // Update accounts
                    await _accountRepository.UpdateAsync(fromAccount);
                    await _accountRepository.UpdateAsync(toAccount);

                    // Add transactions
                    var transactions = new List<Transaction> { outgoingTransaction, incomingTransaction };
                    await _transactionRepository.AddRangeAsync(transactions);

                    // Handle account deactivation for delete operations
                    if (request.TransferBalance == true && request.TransferTransactions == true)
                    {
                        fromAccount.IsActive = false;
                        fromAccount.UpdatedAt = accountUpdateTimestamp;
                        await _accountRepository.UpdateAsync(fromAccount);
                    }
                    return true;
                });

                _logger.LogInformation("Successfully transferred {Amount} {FromCurrency} from account {FromId} to account {ToId} (converted to {ConvertedAmount} {ToCurrency})",
                    transferAmount, fromAccount.Currency, request.FromAccountId, request.ToAccountId, convertedAmount, toAccount.Currency);

                return new TransferResult
                {
                    Success = true,
                    Message = "Transfer completed successfully",
                    TransactionsTransferred = 0,
                    BalanceTransferred = transferAmount,
                    ConvertedBalance = convertedAmount,
                    ExchangeRateUsed = requiresConversion ? exchangeRate : null
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing transfer for user {UserId}", request.UserId);
                return new TransferResult
                {
                    Success = false,
                    Message = "Transfer failed: " + ex.Message,
                    ErrorDetails = ex.Message
                };
            }
        }

        public async Task<TransferResult> DeleteAccountWithTransferAsync(int accountId, int transferToAccountId, Guid userId)
        {
            try
            {
                var transferRequest = new TransferRequest
                {
                    UserId = userId,
                    FromAccountId = accountId,
                    ToAccountId = transferToAccountId,
                    TransferType = "AccountDeletion",
                    Description = "Account deletion transfer",
                    TransferBalance = true,
                    TransferTransactions = true
                };

                var transferResult = await TransferTransactionsAsync(transferRequest);

                if (transferResult.Success)
                {
                    // Deactivate the account instead of deleting (for audit purposes)
                    var accountToDelete = await _accountRepository.GetByIdAsync(accountId);
                    if (accountToDelete != null && accountToDelete.UserId == userId)
                    {
                        accountToDelete.IsActive = false;
                        accountToDelete.UpdatedAt = DateTimeOffset.UtcNow;
                        await _accountRepository.UpdateAsync(accountToDelete);
                    }
                }

                return transferResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting account {AccountId} for user {UserId}", accountId, userId);
                return new TransferResult
                {
                    Success = false,
                    Message = "Failed to delete account",
                    ErrorDetails = ex.Message
                };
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