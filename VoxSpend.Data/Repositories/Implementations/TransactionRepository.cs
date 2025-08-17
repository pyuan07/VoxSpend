using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    /// <summary>
    /// Repository implementation for Transaction operations
    /// </summary>
    public class TransactionRepository : Repository<Transaction>, ITransactionRepository
    {
        public TransactionRepository(AppDbContext dbContext) : base(dbContext)
        {
        }

        public async Task<IReadOnlyList<Transaction>> GetTransactionsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            // Convert dates to UTC DateTimeOffset for consistent querying
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, 999, TimeSpan.Zero);

            return await _dbSet
                .Where(t => t.UserId == userId && 
                           t.TransactionDate >= startDateOffset && 
                           t.TransactionDate <= endDateOffset)
                .Include(t => t.Category)
                .Include(t => t.Account)
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Transaction>> GetTransactionsByCategoryAsync(Guid userId, int categoryId)
        {
            return await _dbContext.Transactions
                .Where(e => e.UserId == userId && e.CategoryId == categoryId)
                .Include(e => e.Category)
                .Include(e => e.Account)
                .OrderByDescending(e => e.TransactionDate)
                .ToListAsync();
        }

        public async Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            // Convert dates to UTC DateTimeOffset for consistent querying
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, 999, TimeSpan.Zero);

            var result = await _dbSet
                .Where(t => t.UserId == userId && 
                           t.TransactionDate >= startDateOffset && 
                           t.TransactionDate <= endDateOffset)
                .Include(t => t.Category)
                .Include(t => t.Account)
                .GroupBy(t => t.Category.Name)
                .Select(g => new { CategoryName = g.Key, TotalAmount = g.Sum(t => t.Amount) })
                .ToListAsync();

            return result.ToDictionary(x => x.CategoryName, x => x.TotalAmount);
        }

        public async Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily")
        {
            // Convert dates to UTC DateTimeOffset for consistent querying
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, 999, TimeSpan.Zero);

            var transactions = await _dbSet
                .Where(t => t.UserId == userId && 
                           t.TransactionDate >= startDateOffset && 
                           t.TransactionDate <= endDateOffset)
                .ToListAsync();

            return groupBy.ToLower() switch
            {
                "weekly" => transactions
                    .GroupBy(e => e.TransactionDate.AddDays(-(int)e.TransactionDate.DayOfWeek).DateTime.Date)
                    .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount)),
                "monthly" => transactions
                    .GroupBy(e => new DateTime(e.TransactionDate.Year, e.TransactionDate.Month, 1))
                    .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount)),
                _ => transactions // daily
                    .GroupBy(e => e.TransactionDate.DateTime.Date)
                    .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount))
            };
        }

        public async Task<IReadOnlyList<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return await _dbContext.Transactions
                    .Where(e => e.UserId == userId)
                    .Include(e => e.Category)
                    .Include(e => e.Account)
                    .OrderByDescending(e => e.TransactionDate)
                    .Take(100) // Limit results
                    .ToListAsync();
            }

            searchTerm = searchTerm.ToLower();
            return await _dbContext.Transactions
                .Where(e => e.UserId == userId && (
                    e.Description.ToLower().Contains(searchTerm) ||
                    e.Notes.ToLower().Contains(searchTerm)
                ))
                .Include(e => e.Category)
                .Include(e => e.Account)
                .OrderByDescending(e => e.TransactionDate)
                .ToListAsync();
        }

        // REMOVED: TransferTransactionsToAccountAsync - This method was breaking expense tracking principles
        // by modifying historical transactions. Proper transfers create new transaction records instead.

        public async Task<int> GetTransactionCountByAccountAsync(Guid userId, int accountId)
        {
            return await _dbSet
                .Where(t => t.UserId == userId && t.AccountId == accountId)
                .CountAsync();
        }

        // Transfer-specific queries for Transaction-only approach
        public async Task<IEnumerable<TransferSummary>> GetTransferHistoryAsync(Guid userId)
        {
            // Fetch transfer transactions and process in memory to avoid complex EF query
            var transferTransactions = await _dbSet
                .Where(t => t.UserId == userId && t.TransferPairId != null)
                .Include(t => t.Account)
                .Include(t => t.Category)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            // Group by transfer pair and create summaries
            return transferTransactions
                .GroupBy(t => t.TransferPairId)
                .Select(CreateTransferSummary)
                .OrderByDescending(t => t.TransferDate)
                .ToList();
        }

        private static TransferSummary CreateTransferSummary(IGrouping<Guid?, Transaction> transferGroup)
        {
            var outgoingTransaction = transferGroup.FirstOrDefault(t => t.Type == TransactionType.TransferOut);
            var incomingTransaction = transferGroup.FirstOrDefault(t => t.Type == TransactionType.TransferIn);

            return new TransferSummary
            {
                TransferPairId = transferGroup.Key,
                OutgoingTransaction = outgoingTransaction != null ? MapToTransactionDto(outgoingTransaction) : null,
                IncomingTransaction = incomingTransaction != null ? MapToTransactionDto(incomingTransaction) : null,
                TransferDate = transferGroup.Min(t => t.CreatedAt),
                FromAmount = outgoingTransaction?.Amount ?? 0,
                ToAmount = incomingTransaction?.Amount ?? 0,
                FromCurrency = outgoingTransaction?.Currency ?? CurrencyCode.USD,
                ToCurrency = incomingTransaction?.Currency ?? CurrencyCode.USD,
                ExchangeRate = transferGroup.FirstOrDefault()?.ExchangeRate,
                Description = transferGroup.FirstOrDefault()?.Description
            };
        }

        private static TransactionDto MapToTransactionDto(Transaction transaction)
        {
            return new TransactionDto
            {
                Id = transaction.Id,
                Description = transaction.Description,
                Amount = transaction.Amount,
                Currency = transaction.Currency,
                Type = transaction.Type,
                TransactionDate = transaction.TransactionDate,
                CategoryId = transaction.CategoryId,
                CategoryName = transaction.Category?.Name,
                AccountId = transaction.AccountId,
                AccountName = transaction.Account?.Name,
                Notes = transaction.Notes,
                TransferPairId = transaction.TransferPairId,
                ExchangeRate = transaction.ExchangeRate,
                OriginalAmount = transaction.OriginalAmount,
                CreatedAt = transaction.CreatedAt,
                UpdatedAt = transaction.UpdatedAt
            };
        }

        public async Task<Transaction?> GetTransferCounterpartAsync(Transaction transfer)
        {
            if (!transfer.TransferPairId.HasValue || (transfer.Type != TransactionType.TransferOut && transfer.Type != TransactionType.TransferIn))
                return null;

            var targetType = transfer.Type == TransactionType.TransferOut
                ? TransactionType.TransferIn
                : TransactionType.TransferOut;

            return await _dbSet
                .Include(t => t.Account)
                .Include(t => t.Category)
                .FirstOrDefaultAsync(t => t.TransferPairId == transfer.TransferPairId && t.Type == targetType);
        }

        public async Task<IEnumerable<Transaction>> GetTransactionsByTransferPairAsync(Guid transferPairId)
        {
            return await _dbSet
                .Where(t => t.TransferPairId == transferPairId)
                .Include(t => t.Account)
                .Include(t => t.Category)
                .OrderBy(t => t.Type) // TransferOut first, then TransferIn
                .ToListAsync();
        }

        public async Task<Transaction?> GetTransactionByTransferPairAndTypeAsync(Guid transferPairId, TransactionType type)
        {
            return await _dbSet
                .Include(t => t.Account)
                .Include(t => t.Category)
                .FirstOrDefaultAsync(t => t.TransferPairId == transferPairId && t.Type == type);
        }
    }
} 