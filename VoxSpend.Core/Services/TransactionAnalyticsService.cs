using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services;

public class TransactionAnalyticsService : ITransactionAnalyticsService
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly IUserService _userService;
    private readonly ICurrencyRateService _currencyRateService;

    public TransactionAnalyticsService(
        ITransactionRepository transactionRepository,
        IUserService userService,
        ICurrencyRateService currencyRateService)
    {
        _transactionRepository = transactionRepository ?? throw new ArgumentNullException(nameof(transactionRepository));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _currencyRateService = currencyRateService ?? throw new ArgumentNullException(nameof(currencyRateService));
    }

    public async Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(
        Guid userId, DateTime startDate, DateTime endDate)
        => await _transactionRepository.GetTransactionSummaryByCategoryAsync(userId, startDate, endDate);

    public async Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(
        Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily")
        => await _transactionRepository.GetTransactionSummaryByTimeAsync(userId, startDate, endDate, groupBy);

    public async Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(Guid userId, DateTime startDate, DateTime endDate)
    {
        var startOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
        var endOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, 999, TimeSpan.Zero);

        var user = await _userService.GetUserByIdAsync(userId)
            ?? throw new ArgumentException($"User with ID {userId} not found");

        var targetCurrency = user.DefaultCurrency.ToString();

        var baseQuery = _transactionRepository.GetQueryable()
            .Where(t => t.UserId == userId && t.TransactionDate >= startOffset && t.TransactionDate <= endOffset);

        var transactions = await baseQuery
            .Select(t => new
            {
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

        // Convert all transaction amounts to the user's default currency
        var converted = new List<(decimal Amount, TransactionType Type, int Year, int Month, int CategoryId, string CategoryName, string CategoryColor)>();
        foreach (var t in transactions)
        {
            var amount = await ConvertAmountAsync(t.Amount, t.Currency, targetCurrency);
            converted.Add((amount, t.Type, t.Year, t.Month, t.CategoryId, t.CategoryName, t.CategoryColor));
        }

        var totalExpenses = converted.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
        var totalIncome = converted.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);

        // Previous period for percentage change
        var periodDays = (endDate - startDate).Days;
        var prevStart = startDate.AddDays(-periodDays);
        var prevStartOffset = new DateTimeOffset(prevStart.Year, prevStart.Month, prevStart.Day, 0, 0, 0, TimeSpan.Zero);
        var prevEndOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);

        var prevTransactions = await _transactionRepository.GetQueryable()
            .Where(t => t.UserId == userId &&
                        t.TransactionDate >= prevStartOffset &&
                        t.TransactionDate < prevEndOffset &&
                        t.Type == TransactionType.Expense)
            .Select(t => new { t.Amount, t.Currency })
            .ToListAsync();

        decimal previousExpenses = 0;
        foreach (var t in prevTransactions)
            previousExpenses += await ConvertAmountAsync(t.Amount, t.Currency, targetCurrency);

        var percentageChange = previousExpenses > 0
            ? ((totalExpenses - previousExpenses) / previousExpenses) * 100
            : 0;

        var monthlyTrends = converted
            .GroupBy(t => new { t.Year, t.Month })
            .Select(g => new MonthlySummaryDto
            {
                Year = g.Key.Year,
                Month = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key.Month),
                TotalExpenses = g.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount),
                TotalIncome = g.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
                TransactionCount = g.Count()
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => DateTime.ParseExact(x.Month, "MMMM", CultureInfo.CurrentCulture).Month)
            .ToList();

        var categoryBreakdown = converted
            .Where(t => t.Type == TransactionType.Expense)
            .GroupBy(t => new { t.CategoryId, t.CategoryName, t.CategoryColor })
            .Select(g => new CategorySummaryDto
            {
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.CategoryName,
                CategoryColor = g.Key.CategoryColor,
                TotalAmount = g.Sum(t => t.Amount),
                TransactionCount = g.Count(),
                Percentage = totalExpenses > 0 ? (g.Sum(t => t.Amount) / totalExpenses) * 100 : 0
            })
            .OrderByDescending(c => c.TotalAmount)
            .ToList();

        var recentRaw = await baseQuery
            .Include(t => t.Category)
            .Include(t => t.Account)
            .OrderByDescending(t => t.TransactionDate)
            .Take(10)
            .ToListAsync();

        var recentTransactions = new List<TransactionDto>();
        foreach (var t in recentRaw)
        {
            var convertedAmount = await ConvertAmountAsync(t.Amount, t.Currency, targetCurrency);
            recentTransactions.Add(new TransactionDto
            {
                Id = t.Id,
                Description = t.Description,
                Amount = convertedAmount,
                Currency = user.DefaultCurrency,
                Type = t.Type,
                TransactionDate = t.TransactionDate,
                CategoryId = t.CategoryId,
                CategoryName = t.Category.Name,
                CategoryColor = t.Category.Color,
                AccountId = t.AccountId,
                AccountName = t.Account?.Name,
                Notes = t.Notes,
                MerchantName = t.MerchantName,
                Location = t.Location,
                IsVoiceGenerated = t.IsVoiceGenerated,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                OriginalAmount = t.Currency != user.DefaultCurrency ? t.Amount : null,
                OriginalCurrency = t.Currency != user.DefaultCurrency ? t.Currency : null
            });
        }

        return new DashboardAnalyticsDto
        {
            TotalExpenses = totalExpenses,
            TotalIncome = totalIncome,
            NetIncome = totalIncome - totalExpenses,
            TransactionCount = converted.Count,
            PercentageChange = percentageChange,
            Period = $"{startDate:MMM yyyy} - {endDate:MMM yyyy}",
            MonthlyTrends = monthlyTrends,
            CategoryBreakdown = categoryBreakdown,
            RecentTransactions = recentTransactions,
            Currency = targetCurrency
        };
    }

    private async Task<decimal> ConvertAmountAsync(decimal amount, CurrencyCode currency, string targetCurrency)
    {
        if (currency.ToString() == targetCurrency)
            return amount;
        return await _currencyRateService.ConvertCurrencyAsync(amount, currency.ToString(), targetCurrency);
    }
}
