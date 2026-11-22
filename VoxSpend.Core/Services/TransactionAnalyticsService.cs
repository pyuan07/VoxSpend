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

    /// <summary>Longest period (in days) a single report may cover.</summary>
    public const int MaxReportDays = 366 * 5;

    public async Task<ReportDto> GetReportAsync(Guid userId, ReportQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.EndDate < query.StartDate)
            throw new ArgumentException("End date must not be before start date.", nameof(query));
        if (query.EndDate.DayNumber - query.StartDate.DayNumber >= MaxReportDays)
            throw new ArgumentException($"A report can cover at most {MaxReportDays} days.", nameof(query));

        var user = await _userService.GetUserByIdAsync(userId)
            ?? throw new ArgumentException($"User with ID {userId} not found");
        var targetCurrency = user.DefaultCurrency.ToString();
        var timeZone = ResolveTimeZone(query.TimeZoneId);

        // Period boundaries are local midnights in the user's time zone, expressed in UTC
        // (Npgsql only accepts UTC offsets for timestamptz parameters). The end is exclusive.
        var from = StartOfDayUtc(query.StartDate, timeZone);
        var to = StartOfDayUtc(query.EndDate.AddDays(1), timeZone);

        var transactions = _transactionRepository.GetQueryable()
            .Where(t => t.UserId == userId
                        && t.TransactionDate >= from
                        && t.TransactionDate < to
                        && (t.Type == TransactionType.Expense || t.Type == TransactionType.Income));

        if (query.AccountId is int accountId)
            transactions = transactions.Where(t => t.AccountId == accountId);

        var rows = await transactions
            .Select(t => new
            {
                t.Amount,
                t.Currency,
                t.Type,
                t.TransactionDate,
                t.CategoryId,
                CategoryName = t.Category.Name,
                CategoryColor = t.Category.Color
            })
            .ToListAsync();

        var items = new List<ReportItem>(rows.Count);
        foreach (var row in rows)
        {
            var amount = await ConvertAmountAsync(row.Amount, row.Currency, targetCurrency);
            var local = TimeZoneInfo.ConvertTime(row.TransactionDate, timeZone);
            items.Add(new ReportItem(amount, row.Type, local.Year, local.Month, row.CategoryId, row.CategoryName, row.CategoryColor));
        }

        var totalIncome = items.Where(i => i.Type == TransactionType.Income).Sum(i => i.Amount);
        var totalExpenses = items.Where(i => i.Type == TransactionType.Expense).Sum(i => i.Amount);

        return new ReportDto
        {
            StartDate = query.StartDate,
            EndDate = query.EndDate,
            TimeZone = timeZone.Id,
            Currency = targetCurrency,
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            NetIncome = totalIncome - totalExpenses,
            TransactionCount = items.Count,
            Months = BuildMonths(query.StartDate, query.EndDate, items),
            ExpenseCategories = BuildExpenseCategories(items, totalExpenses)
        };
    }

    private sealed record ReportItem(
        decimal Amount, TransactionType Type, int Year, int Month, int CategoryId, string CategoryName, string CategoryColor);

    private static List<ReportMonthDto> BuildMonths(DateOnly start, DateOnly end, List<ReportItem> items)
    {
        var byMonth = items
            .GroupBy(i => (i.Year, i.Month))
            .ToDictionary(g => g.Key, g => g.ToList());

        var months = new List<ReportMonthDto>();
        for (var month = new DateOnly(start.Year, start.Month, 1); month <= end; month = month.AddMonths(1))
        {
            var monthItems = byMonth.GetValueOrDefault((month.Year, month.Month)) ?? new List<ReportItem>();
            months.Add(new ReportMonthDto
            {
                Year = month.Year,
                Month = month.Month,
                TotalIncome = monthItems.Where(i => i.Type == TransactionType.Income).Sum(i => i.Amount),
                TotalExpenses = monthItems.Where(i => i.Type == TransactionType.Expense).Sum(i => i.Amount),
                TransactionCount = monthItems.Count
            });
        }
        return months;
    }

    private static List<CategorySummaryDto> BuildExpenseCategories(List<ReportItem> items, decimal totalExpenses)
        => items
            .Where(i => i.Type == TransactionType.Expense)
            .GroupBy(i => new { i.CategoryId, i.CategoryName, i.CategoryColor })
            .Select(g =>
            {
                var total = g.Sum(i => i.Amount);
                return new CategorySummaryDto
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.CategoryName,
                    CategoryColor = g.Key.CategoryColor,
                    TotalAmount = total,
                    TransactionCount = g.Count(),
                    Percentage = totalExpenses > 0 ? Math.Round(total / totalExpenses * 100, 2) : 0
                };
            })
            .OrderByDescending(c => c.TotalAmount)
            .ToList();

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return TimeZoneInfo.Utc;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    /// <summary>
    /// UTC instant at which <paramref name="date"/> begins in <paramref name="timeZone"/>.
    /// If local midnight is skipped by a DST change, the standard offset yields the first valid instant of the day.
    /// </summary>
    private static DateTimeOffset StartOfDayUtc(DateOnly date, TimeZoneInfo timeZone)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(localMidnight, timeZone.GetUtcOffset(localMidnight)).ToUniversalTime();
    }

    private async Task<decimal> ConvertAmountAsync(decimal amount, CurrencyCode currency, string targetCurrency)
    {
        if (currency.ToString() == targetCurrency)
            return amount;
        return await _currencyRateService.ConvertCurrencyAsync(amount, currency.ToString(), targetCurrency);
    }
}
