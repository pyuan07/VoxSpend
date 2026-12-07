using Microsoft.EntityFrameworkCore;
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

        public async Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            // Convert dates to UTC DateTimeOffset for consistent querying
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, 999, TimeSpan.Zero);

            var result = await _dbSet
                .AsNoTracking()
                .Where(t => t.UserId == userId && 
                           t.TransactionDate >= startDateOffset && 
                           t.TransactionDate <= endDateOffset)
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
                .AsNoTracking()
                .Where(t => t.UserId == userId && 
                           t.TransactionDate >= startDateOffset && 
                           t.TransactionDate <= endDateOffset)
                .Select(t => new { t.TransactionDate, t.Amount })
                .ToListAsync();

            return groupBy.ToLower() switch
            {
                "weekly" => transactions
                    .GroupBy(e => e.TransactionDate.AddDays(-(int)e.TransactionDate.DayOfWeek).DateTime.Date)
                    .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount)),
                "monthly" => transactions
                    .GroupBy(e => new DateTime(e.TransactionDate.Year, e.TransactionDate.Month, 1, 0, 0, 0, DateTimeKind.Unspecified))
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
                    e.Notes != null && e.Notes.ToLower().Contains(searchTerm)
                ))
                .Include(e => e.Category)
                .Include(e => e.Account)
                .OrderByDescending(e => e.TransactionDate)
                .ToListAsync();
        }

        // REMOVED: TransferTransactionsToAccountAsync - This method was breaking expense tracking principles
        // by modifying historical transactions. Proper transfers create new transaction records instead.

        // Transfer-specific queries for Transaction-only approach
        public async Task<IEnumerable<IGrouping<Guid?, Transaction>>> GetTransferTransactionsGroupedAsync(Guid userId)
        {
            // Fetch transfer transactions and group by TransferPairId
            var transferTransactions = await _dbSet
                .Where(t => t.UserId == userId && t.TransferPairId != null)
                .Include(t => t.Account)
                .Include(t => t.Category)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            // Group by transfer pair and return grouped entities
            return transferTransactions
                .GroupBy(t => t.TransferPairId)
                .OrderByDescending(g => g.Min(t => t.CreatedAt))
                .ToList();
        }
    }
} 