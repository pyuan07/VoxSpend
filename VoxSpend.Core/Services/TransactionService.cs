using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Filters;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Implementation of the Transaction service
    /// </summary>
    public class TransactionService : ITransactionService
    {
        private readonly ITransactionRepository _transactionRepository;
        private readonly ICategoryService _categoryService;
        private readonly ITagService _tagService;
        private readonly IAccountService _accountService;
        private readonly IMapper _mapper;
        private readonly ICurrencyRateService _currencyRateService;
        private readonly IUserService _userService;

        public TransactionService(
            ITransactionRepository transactionRepository, 
            ICategoryService categoryService, 
            ITagService tagService, 
            IAccountService accountService, 
            IMapper mapper,
            ICurrencyRateService currencyRateService,
            IUserService userService)
        {
            _transactionRepository = transactionRepository ?? throw new ArgumentNullException(nameof(transactionRepository));
            _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
            _tagService = tagService ?? throw new ArgumentNullException(nameof(tagService));
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currencyRateService = currencyRateService ?? throw new ArgumentNullException(nameof(currencyRateService));
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        }

        /// <summary>
        /// Get filtered, sorted, and paginated Transactions
        /// </summary>
        public async Task<PagedResult<TransactionDto>> GetTransactionsAsync(TransactionFilterSpecification filter)
        {
            var query = _transactionRepository.GetQueryable();
            
            // Apply all filtering and sorting in SQL
            query = filter.ApplyTo(query);
            
            // Include related data
            query = query.Include(e => e.Category)
                         .Include(e => e.TransactionTags)
                         .ThenInclude(tt => tt.Tag);

            // Get total count before pagination
            var totalCount = await query.CountAsync();

            // Apply pagination in SQL
            var skip = (filter.Page - 1) * filter.PageSize;
            var pagedTransactions = await query
                .Skip(skip)
                .Take(filter.PageSize)
                .ToListAsync();

            // Calculate total pages
            var totalPages = totalCount > 0 ? (int)Math.Ceiling(totalCount / (double)filter.PageSize) : 0;

            var transactionDtos = pagedTransactions.Select(e => e.MapTo<Transaction, TransactionDto>(_mapper)).ToList();

            return new PagedResult<TransactionDto>
            {
                Items = transactionDtos,
                Pagination = new PaginationMetadata
                {
                    TotalCount = totalCount,
                    Page = filter.Page,
                    PageSize = filter.PageSize,
                    TotalPages = totalPages
                }
            };
        }

        /// <summary>
        /// Apply simple pagination - simplified from smart pagination for better maintainability
        /// </summary>
        // This method is no longer needed since we use SQL pagination
        [Obsolete("Use SQL pagination instead")]
        private List<Transaction> ApplySmartPaging(List<Transaction> transactions, int page, int pageSize)
        {
            var skip = (page - 1) * pageSize;
            return transactions.Skip(skip).Take(pageSize).ToList();
        }

        /// <summary>
        /// Calculate total pages for pagination
        /// </summary>
        // This method is no longer needed since we use SQL pagination
        [Obsolete("Use SQL pagination instead")]
        private int CalculateSmartPaginationTotalPages(List<Transaction> transactions, int pageSize)
        {
            return transactions.Any() ? (int)Math.Ceiling(transactions.Count / (double)pageSize) : 0;
        }

        public async Task<Transaction> GetTransactionByIdAsync(int id, Guid userId)
        {
            var Transaction = await _transactionRepository.FirstOrDefaultAsync(e => e.Id == id);

            if (Transaction == null)
            {
                throw new EntityNotFoundException(typeof(Transaction), id);
            }

            if (Transaction.UserId != userId)
            {
                throw new UnauthorizedException("You are not authorized to access this Transaction");
            }

            return Transaction;
        }

        public async Task<IEnumerable<Transaction>> GetTransactionsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            return await _transactionRepository.GetTransactionsByDateRangeAsync(userId, startDate, endDate);
        }

        public async Task<IEnumerable<Transaction>> GetTransactionsByCategoryAsync(Guid userId, int categoryId)
        {
            return await _transactionRepository.GetTransactionsByCategoryAsync(userId, categoryId);
        }

        public async Task<Transaction> CreateTransactionAsync(CreateTransactionDto createTransactionDto, Guid userId)
        {
            var category = await _categoryService.GetCategoryByIdAsync(createTransactionDto.CategoryId);
            if (category == null)
            {
                throw new ValidationException($"Category with ID {createTransactionDto.CategoryId} does not exist");
            }

            // Validate tags if provided
            if (createTransactionDto.TagIds?.Any() == true)
            {
                var validTags = await _tagService.GetTagsByIdsAsync(createTransactionDto.TagIds, userId);
                if (validTags.Count() != createTransactionDto.TagIds.Count)
                {
                    throw new ValidationException("One or more tags are invalid or do not exist");
                }
            }

            var transactionEntity = createTransactionDto.MapTo<CreateTransactionDto, Transaction>(_mapper);

            transactionEntity.UserId = userId;
            // Only set the CategoryId to avoid entity tracking conflicts
            transactionEntity.CategoryId = category.Id;
            transactionEntity.Category = null;

            var createdTransaction = await _transactionRepository.AddAsync(transactionEntity);

            // Associate tags if provided
            if (createTransactionDto.TagIds?.Any() == true)
            {
                await _tagService.AssociateTagsWithTransactionAsync(createdTransaction.Id, createTransactionDto.TagIds);
            }

            // Update account balance
            if (createTransactionDto.AccountId > 0)
            {
                var balanceUpdateAmount = GetBalanceUpdateAmount(createTransactionDto.OriginalAmount, createdTransaction.Amount);
                await UpdateAccountBalanceAsync(createTransactionDto.AccountId, balanceUpdateAmount, createdTransaction.Type, userId);
            }

            return createdTransaction;
        }

        public async Task<IEnumerable<Transaction>> CreateTransactionByBatchAsync(IEnumerable<CreateTransactionDto> createTransactionDtos, Guid userId)
        {
            if (createTransactionDtos == null || !createTransactionDtos.Any())
            {
                throw new ValidationException("No transactions provided for batch creation");
            }

            var createdTransactions = new List<Transaction>();
            var validationErrors = new List<string>();

            // Pre-validate all categories to avoid multiple database calls
            var uniqueCategoryIds = createTransactionDtos.Select(dto => dto.CategoryId).Distinct().ToList();
            var categoryDictionary = new Dictionary<int, bool>();
            
            foreach (var categoryId in uniqueCategoryIds)
            {
                var category = await _categoryService.GetCategoryByIdAsync(categoryId);
                categoryDictionary[categoryId] = category != null;
            }

            // Process each transaction
            foreach (var transactionDto in createTransactionDtos)
            {
                if (!categoryDictionary[transactionDto.CategoryId])
                {
                    validationErrors.Add($"Category with ID {transactionDto.CategoryId} does not exist");
                    continue;
                }

                var transactionEntity = transactionDto.MapTo<CreateTransactionDto, Transaction>(_mapper);
                transactionEntity.UserId = userId;
                transactionEntity.CategoryId = transactionDto.CategoryId;
                transactionEntity.Category = null;
                
                createdTransactions.Add(transactionEntity);
            }

            // If any validation errors occurred, throw exception
            if (validationErrors.Any())
            {
                throw new ValidationException($"Validation errors occurred during batch creation: {string.Join(", ", validationErrors)}");
            }

            // Add all transactions in a single operation
            var savedTransactions = await _transactionRepository.AddRangeAsync(createdTransactions);

            // Update account balances for each transaction
            var transactionDtoList = createTransactionDtos.ToList();
            var savedTransactionList = savedTransactions.ToList();
            
            for (int i = 0; i < savedTransactionList.Count; i++)
            {
                var transaction = savedTransactionList[i];
                var originalDto = transactionDtoList[i];
                
                if (originalDto.AccountId > 0)
                {
                    var balanceUpdateAmount = GetBalanceUpdateAmount(originalDto.OriginalAmount, transaction.Amount);
                    await UpdateAccountBalanceAsync(originalDto.AccountId, balanceUpdateAmount, transaction.Type, userId);
                }
            }

            return savedTransactions;
        }

        public async Task<Transaction> UpdateTransactionAsync(long id, UpdateTransactionDto updateTransactionDto, Guid userId)
        {
            var existingTransaction = await _transactionRepository.GetByIdAsync(id);
            if (existingTransaction == null)
            {
                throw new EntityNotFoundException(typeof(Transaction), id);
            }
            if (existingTransaction.UserId != userId)
            {
                throw new UnauthorizedException("You are not authorized to update this Transaction");
            }

            var category = await _categoryService.GetCategoryByIdAsync(updateTransactionDto.CategoryId);
            if (category == null)
            {
                throw new ValidationException($"Category with ID {updateTransactionDto.CategoryId} does not exist or is not accessible");
            }

            // Validate tags if provided
            if (updateTransactionDto.TagIds?.Any() == true)
            {
                var validTags = await _tagService.GetTagsByIdsAsync(updateTransactionDto.TagIds, userId);
                if (validTags.Count() != updateTransactionDto.TagIds.Count)
                {
                    throw new ValidationException("One or more tags are invalid or do not exist");
                }
            }

            // Store original values for account balance reversal
            var originalAccountId = existingTransaction.AccountId;
            var originalAmount = GetBalanceUpdateAmount(existingTransaction.OriginalAmount, existingTransaction.Amount);
            var originalType = existingTransaction.Type;
            
            // Update transaction properties
            existingTransaction.Amount = updateTransactionDto.Amount;
            existingTransaction.Description = updateTransactionDto.Description;
            existingTransaction.TransactionDate = updateTransactionDto.TransactionDate.ToUniversalTime();
            existingTransaction.CategoryId = updateTransactionDto.CategoryId;
            existingTransaction.AccountId = updateTransactionDto.AccountId;
            existingTransaction.Notes = updateTransactionDto.Notes;
            existingTransaction.UpdatedAt = DateTimeOffset.UtcNow;

            // Update tag associations
            if (updateTransactionDto.TagIds != null)
            {
                if (updateTransactionDto.TagIds.Any())
                {
                    await _tagService.AssociateTagsWithTransactionAsync(id, updateTransactionDto.TagIds);
                }
                else
                {
                    await _tagService.RemoveTagsFromTransactionAsync(id);
                }
            }

            // Handle account balance updates
            if (originalAccountId > 0 && updateTransactionDto.AccountId > 0)
            {
                if (originalAccountId == updateTransactionDto.AccountId)
                {
                    // Same account: reverse original transaction and apply new one
                    await ReverseAccountBalanceAsync(originalAccountId, originalAmount, originalType, userId);
                    
                    var newBalanceUpdateAmount = GetBalanceUpdateAmount(updateTransactionDto.OriginalAmount, updateTransactionDto.Amount);
                    await UpdateAccountBalanceAsync(updateTransactionDto.AccountId, newBalanceUpdateAmount, updateTransactionDto.Type, userId);
                }
                else
                {
                    // Different accounts: reverse from original account and add to new account
                    await ReverseAccountBalanceAsync(originalAccountId, originalAmount, originalType, userId);
                    
                    var newBalanceUpdateAmount = GetBalanceUpdateAmount(updateTransactionDto.OriginalAmount, updateTransactionDto.Amount);
                    await UpdateAccountBalanceAsync(updateTransactionDto.AccountId, newBalanceUpdateAmount, updateTransactionDto.Type, userId);
                }
            }
            else if (originalAccountId > 0)
            {
                // Account was removed: reverse the original transaction
                await ReverseAccountBalanceAsync(originalAccountId, originalAmount, originalType, userId);
            }
            else if (updateTransactionDto.AccountId > 0)
            {
                // Account was added: apply the new transaction
                var newBalanceUpdateAmount = GetBalanceUpdateAmount(updateTransactionDto.OriginalAmount, updateTransactionDto.Amount);
                await UpdateAccountBalanceAsync(updateTransactionDto.AccountId, newBalanceUpdateAmount, updateTransactionDto.Type, userId);
            }

            await _transactionRepository.UpdateAsync(existingTransaction);
            return existingTransaction;
        }

        public async Task<bool> DeleteTransactionAsync(long id, Guid userId)
        {
            var Transaction = await _transactionRepository.FirstOrDefaultAsync(e => e.Id == id);

            if (Transaction == null)
            {
                throw new EntityNotFoundException(typeof(Transaction), id);
            }

            if (Transaction.UserId != userId)
            {
                throw new UnauthorizedException("You are not authorized to delete this Transaction");
            }

            // Reverse account balance if the transaction had an account
            if (Transaction.AccountId > 0)
            {
                var reversalAmount = GetBalanceUpdateAmount(Transaction.OriginalAmount, Transaction.Amount);
                await ReverseAccountBalanceAsync(Transaction.AccountId, reversalAmount, Transaction.Type, userId);
            }

            await _transactionRepository.DeleteAsync(Transaction);
            return true;
        }

        public async Task<IEnumerable<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm)
        {
            return await _transactionRepository.SearchTransactionsAsync(userId, searchTerm);
        }

        public async Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            return await _transactionRepository.GetTransactionSummaryByCategoryAsync(userId, startDate, endDate);
        }

        public async Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily")
        {
            return await _transactionRepository.GetTransactionSummaryByTimeAsync(userId, startDate, endDate, groupBy);
        }

        public async Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            // Convert DateTime to UTC DateTimeOffset to avoid PostgreSQL timezone issues
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, 999, TimeSpan.Zero);

            // Get user's default currency for conversion
            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
                throw new ArgumentException($"User with ID {userId} not found");

            var userDefaultCurrency = user.DefaultCurrency.ToString();

            var baseQuery = _transactionRepository.GetQueryable()
                .Where(t => t.UserId == userId && t.TransactionDate >= startDateOffset && t.TransactionDate <= endDateOffset);

            // Get all transactions for currency conversion processing
            var transactions = await baseQuery
                .Select(t => new { 
                    t.Amount, 
                    t.Currency, 
                    t.Type, 
                    t.TransactionDate.Year,
                    t.TransactionDate.Month,
                    t.CategoryId,
                    CategoryName = t.Category.Name,
                    CategoryColor = t.Category.Color
                })
                .ToListAsync();

            // Convert all amounts to user's default currency
            var convertedTransactions = new List<(decimal ConvertedAmount, Data.Enums.TransactionType Type, int Year, int Month, int CategoryId, string CategoryName, string CategoryColor)>();
            
            foreach (var transaction in transactions)
            {
                decimal convertedAmount;
                if (transaction.Currency.ToString() == userDefaultCurrency)
                {
                    convertedAmount = transaction.Amount;
                }
                else
                {
                    // Convert to user's default currency
                    convertedAmount = await _currencyRateService.ConvertCurrencyAsync(
                        transaction.Amount, 
                        transaction.Currency.ToString(), 
                        userDefaultCurrency);
                }
                
                convertedTransactions.Add((convertedAmount, transaction.Type, transaction.Year, transaction.Month, transaction.CategoryId, transaction.CategoryName, transaction.CategoryColor));
            }

            // Calculate current period stats with converted amounts
            var totalExpenses = convertedTransactions
                .Where(t => t.Type == Data.Enums.TransactionType.Expense)
                .Sum(t => t.ConvertedAmount);
            
            var totalIncome = convertedTransactions
                .Where(t => t.Type == Data.Enums.TransactionType.Income)
                .Sum(t => t.ConvertedAmount);
            
            var transactionCount = convertedTransactions.Count;

            // Get previous period for comparison
            var periodDays = (endDate - startDate).Days;
            var previousStart = startDate.AddDays(-periodDays);
            var previousEnd = startDate;

            var previousStartOffset = new DateTimeOffset(previousStart.Year, previousStart.Month, previousStart.Day, 0, 0, 0, TimeSpan.Zero);
            var previousEndOffset = new DateTimeOffset(previousEnd.Year, previousEnd.Month, previousEnd.Day, 0, 0, 0, TimeSpan.Zero);

            // Get previous period transactions for comparison
            var previousTransactions = await _transactionRepository.GetQueryable()
                .Where(t => t.UserId == userId && 
                           t.TransactionDate >= previousStartOffset && 
                           t.TransactionDate < previousEndOffset &&
                           t.Type == Data.Enums.TransactionType.Expense)
                .Select(t => new { t.Amount, t.Currency })
                .ToListAsync();

            // Convert previous period amounts to user's default currency
            decimal previousExpenses = 0;
            foreach (var prevTransaction in previousTransactions)
            {
                if (prevTransaction.Currency.ToString() == userDefaultCurrency)
                {
                    previousExpenses += prevTransaction.Amount;
                }
                else
                {
                    var convertedAmount = await _currencyRateService.ConvertCurrencyAsync(
                        prevTransaction.Amount,
                        prevTransaction.Currency.ToString(),
                        userDefaultCurrency);
                    previousExpenses += convertedAmount;
                }
            }

            var percentageChange = previousExpenses > 0 
                ? ((totalExpenses - previousExpenses) / previousExpenses) * 100 
                : 0;

            // Monthly trends with converted amounts
            var monthlyTrends = convertedTransactions
                .GroupBy(t => new { t.Year, t.Month })
                .Select(g => new MonthlySummaryDto
                {
                    Year = g.Key.Year,
                    Month = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key.Month),
                    TotalExpenses = g.Where(t => t.Type == Data.Enums.TransactionType.Expense).Sum(t => t.ConvertedAmount),
                    TotalIncome = g.Where(t => t.Type == Data.Enums.TransactionType.Income).Sum(t => t.ConvertedAmount),
                    TransactionCount = g.Count()
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => DateTime.ParseExact(x.Month, "MMMM", CultureInfo.CurrentCulture).Month)
                .ToList();

            // Category breakdown with converted amounts (expenses only)
            var categoryBreakdown = convertedTransactions
                .Where(t => t.Type == Data.Enums.TransactionType.Expense)
                .GroupBy(t => new { t.CategoryId, t.CategoryName, t.CategoryColor })
                .Select(g => new CategorySummaryDto
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.CategoryName,
                    CategoryColor = g.Key.CategoryColor,
                    TotalAmount = g.Sum(t => t.ConvertedAmount),
                    TransactionCount = g.Count(),
                    Percentage = totalExpenses > 0 ? (g.Sum(t => t.ConvertedAmount) / totalExpenses) * 100 : 0
                })
                .OrderByDescending(c => c.TotalAmount)
                .ToList();

            // Recent transactions (last 10) - convert amounts to user default currency
            var recentTransactionsRaw = await baseQuery
                .Include(t => t.Category)
                .Include(t => t.Account)
                .OrderByDescending(t => t.TransactionDate)
                .Take(10)
                .ToListAsync();

            var recentTransactions = new List<TransactionDto>();
            foreach (var transaction in recentTransactionsRaw)
            {
                decimal convertedAmount;
                if (transaction.Currency.ToString() == userDefaultCurrency)
                {
                    convertedAmount = transaction.Amount;
                }
                else
                {
                    convertedAmount = await _currencyRateService.ConvertCurrencyAsync(
                        transaction.Amount,
                        transaction.Currency.ToString(),
                        userDefaultCurrency);
                }

                recentTransactions.Add(new TransactionDto
                {
                    Id = transaction.Id,
                    Description = transaction.Description,
                    Amount = convertedAmount, // Converted amount
                    Currency = user.DefaultCurrency, // User's default currency
                    Type = transaction.Type,
                    TransactionDate = transaction.TransactionDate,
                    CategoryId = transaction.CategoryId,
                    CategoryName = transaction.Category.Name,
                    CategoryColor = transaction.Category.Color,
                    AccountId = transaction.AccountId,
                    AccountName = transaction.Account.Name,
                    Notes = transaction.Notes,
                    MerchantName = transaction.MerchantName,
                    Location = transaction.Location,
                    IsVoiceGenerated = transaction.IsVoiceGenerated,
                    CreatedAt = transaction.CreatedAt,
                    UpdatedAt = transaction.UpdatedAt,
                    // Keep original transaction details for reference
                    OriginalAmount = transaction.Currency != user.DefaultCurrency ? transaction.Amount : null,
                    OriginalCurrency = transaction.Currency != user.DefaultCurrency ? transaction.Currency : null
                });
            }

            return new DashboardAnalyticsDto
            {
                TotalExpenses = totalExpenses,
                TotalIncome = totalIncome,
                NetIncome = totalIncome - totalExpenses,
                TransactionCount = transactionCount,
                PercentageChange = percentageChange,
                Period = $"{startDate:MMM yyyy} - {endDate:MMM yyyy}",
                MonthlyTrends = monthlyTrends,
                CategoryBreakdown = categoryBreakdown,
                RecentTransactions = recentTransactions,
                // Add currency information to the response
                Currency = userDefaultCurrency
            };
        }

        public async Task<string> ExportTransactionsToCsvAsync(TransactionFilterSpecification filter)
        {
            var query = _transactionRepository.GetQueryable();
            query = filter.ApplyTo(query);

            var transactions = await query
                .Include(t => t.Category)
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();

            var csv = new StringBuilder();
            csv.AppendLine("Date,Description,Amount,Type,Category,Currency,Notes,Voice Generated");

            foreach (var transaction in transactions)
            {
                csv.AppendLine($"{transaction.TransactionDate:yyyy-MM-dd HH:mm:ss}," +
                             $"\"{transaction.Description}\"," +
                             $"{transaction.Amount}," +
                             $"{transaction.Type}," +
                             $"\"{transaction.Category?.Name ?? "Uncategorized"}\"," +
                             $"{transaction.Currency}," +
                             $"\"{transaction.Notes ?? ""}\"," +
                             $"{transaction.IsVoiceGenerated}");
            }

            return csv.ToString();
        }

        public async Task<byte[]> ExportTransactionsToExcelAsync(TransactionFilterSpecification filter)
        {
            // For now, return CSV as bytes - you can implement Excel generation later with a library like ClosedXML
            var csvContent = await ExportTransactionsToCsvAsync(filter);
            return Encoding.UTF8.GetBytes(csvContent);
        }

        /// <summary>
        /// Calculate the correct amount to use for account balance updates.
        /// For cross-currency transactions, use the original amount (account currency).
        /// For same-currency transactions, use the transaction amount.
        /// </summary>
        /// <param name="originalAmount">The original amount in account currency (for cross-currency transactions)</param>
        /// <param name="transactionAmount">The transaction amount in transaction currency</param>
        /// <returns>The amount to use for balance calculations</returns>
        private static decimal GetBalanceUpdateAmount(decimal? originalAmount, decimal transactionAmount)
        {
            return originalAmount ?? transactionAmount;
        }

        /// <summary>
        /// Update account balance when a transaction is created or updated
        /// </summary>
        /// <param name="accountId">The account ID to update</param>
        /// <param name="amount">The transaction amount</param>
        /// <param name="transactionType">The transaction type (Expense or Income)</param>
        /// <param name="userId">The user ID for security validation</param>
        private async Task UpdateAccountBalanceAsync(int accountId, decimal amount, TransactionType transactionType, Guid userId)
        {
            // Get the account to ensure it belongs to the user
            var account = await _accountService.GetAccountByIdAsync(accountId, userId);
            if (account == null)
            {
                throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");
            }

            // Calculate the balance change
            // For expenses: subtract from account balance
            // For income: add to account balance
            decimal balanceChange = transactionType == TransactionType.Expense ? -amount : amount;

            // Update the account balance
            decimal newBalance = account.Balance + balanceChange;
            await _accountService.UpdateAccountBalanceAsync(accountId, newBalance, userId);
        }

        /// <summary>
        /// Reverse account balance change when a transaction is updated or deleted
        /// </summary>
        /// <param name="accountId">The account ID to update</param>
        /// <param name="amount">The original transaction amount</param>
        /// <param name="transactionType">The original transaction type</param>
        /// <param name="userId">The user ID for security validation</param>
        private async Task ReverseAccountBalanceAsync(int accountId, decimal amount, TransactionType transactionType, Guid userId)
        {
            // Get the account to ensure it belongs to the user
            var account = await _accountService.GetAccountByIdAsync(accountId, userId);
            if (account == null)
            {
                throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");
            }

            // Calculate the reverse balance change
            // For expenses: add back to account balance (opposite of original subtraction)
            // For income: subtract from account balance (opposite of original addition)
            decimal reverseBalanceChange = transactionType == TransactionType.Expense ? amount : -amount;

            // Update the account balance
            decimal newBalance = account.Balance + reverseBalanceChange;
            await _accountService.UpdateAccountBalanceAsync(accountId, newBalance, userId);
        }
    }
}