using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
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
            // Convert dates to DateTimeOffset
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, TimeSpan.Zero);
            
            // First get all transactions for the user
            var transactions = await _dbContext.Transactions
                .Where(e => e.UserId == userId)
                .Include(e => e.Category)
                .ToListAsync();
            
            // Then filter by date in memory
            return transactions
                .Where(e => e.TransactionDate >= startDateOffset && e.TransactionDate <= endDateOffset)
                .OrderByDescending(e => e.TransactionDate)
                .ToList();
        }

        public async Task<IReadOnlyList<Transaction>> GetTransactionsByCategoryAsync(Guid userId, int categoryId)
        {
            return await _dbContext.Transactions
                .Where(e => e.UserId == userId && e.CategoryId == categoryId)
                .Include(e => e.Category)
                .OrderByDescending(e => e.TransactionDate)
                .ToListAsync();
        }

        public async Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            // Convert dates to DateTimeOffset
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, TimeSpan.Zero);

            // First get all transactions for the user
            var transactions = await _dbContext.Transactions
                .Where(e => e.UserId == userId)
                .Include(e => e.Category)
                .ToListAsync();
            
            // Then filter by date and group in memory
            return transactions
                .Where(e => e.TransactionDate >= startDateOffset && e.TransactionDate <= endDateOffset)
                .GroupBy(e => e.Category.Name)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
        }

        public async Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily")
        {
            // Convert dates to DateTimeOffset
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, TimeSpan.Zero);

            // First get all transactions for the user
            var transactions = await _dbContext.Transactions
                .Where(e => e.UserId == userId)
                .ToListAsync();
            
            // Then filter by date and group in memory
            var filteredTransactions = transactions
                .Where(e => e.TransactionDate >= startDateOffset && e.TransactionDate <= endDateOffset)
                .ToList();

            // Group by different time periods
            if (groupBy.ToLower() == "monthly")
            {
                return filteredTransactions
                    .GroupBy(e => new DateTime(e.TransactionDate.Year, e.TransactionDate.Month, 1))
                    .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
            }
            else if (groupBy.ToLower() == "weekly")
            {
                // Calculate the start of the week (Sunday)
                return filteredTransactions
                    .GroupBy(e => e.TransactionDate.AddDays(-(int)e.TransactionDate.DayOfWeek).DateTime)
                    .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
            }
            else // daily
            {
                return filteredTransactions
                    .GroupBy(e => e.TransactionDate.Date)
                    .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
            }
        }

        public async Task<IReadOnlyList<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return await _dbContext.Transactions
                    .Where(e => e.UserId == userId)
                    .Include(e => e.Category)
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
                .OrderByDescending(e => e.TransactionDate)
                .ToListAsync();
        }
    }
} 