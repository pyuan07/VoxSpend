using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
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
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.TransactionDate >= startOffset && t.TransactionDate <= endOffset);

        var transactions = await baseQuery
            .Select(t => new
            {
                t.Amount,
                t.Currency,
                t.Type,
                t.TransactionDate,
                t.TransactionDate.Year,
                t.TransactionDate.Month,
                t.CategoryId,
                CategoryName = t.Category.Name,
                CategoryColor = t.Category.Color
            })
            .ToListAsync();

        // Memoize per-(currency, day) rate lookups across current period, previous period, and recent list
        var rateCache = new Dictionary<(CurrencyCode Currency, DateOnly Day), decimal?>();

        // Convert all transaction amounts to the user's default currency
        var converted = new List<(decimal Amount, TransactionType Type, int Year, int Month, int CategoryId, string CategoryName, string CategoryColor)>();
        foreach (var t in transactions)
        {
            var amount = await ConvertAmountAsync(t.Amount, t.Currency, targetCurrency, t.TransactionDate, rateCache);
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
            .AsNoTracking()
            .Where(t => t.UserId == userId &&
                        t.TransactionDate >= prevStartOffset &&
                        t.TransactionDate < prevEndOffset &&
                        t.Type == TransactionType.Expense)
            .Select(t => new { t.Amount, t.Currency, t.TransactionDate })
            .ToListAsync();

        decimal previousExpenses = 0;
        foreach (var t in prevTransactions)
            previousExpenses += await ConvertAmountAsync(t.Amount, t.Currency, targetCurrency, t.TransactionDate, rateCache);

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
            var convertedAmount = await ConvertAmountAsync(t.Amount, t.Currency, targetCurrency, t.TransactionDate, rateCache);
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

    public async Task<DashboardAnalyticsDto> GetMonthlyAnalyticsAsync(Guid userId, int year, int month, DateOnly? today = null)
    {
        if (year is < 2 or > 9998 || month is < 1 or > 12)
            throw new ArgumentException("Not a valid month.");

        var now = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var previousStart = start.AddMonths(-1);
        var previousEnd = start.AddDays(-1);
        var sameDays = now.Year == year && now.Month == month && now.Day < DateTime.DaysInMonth(year, month);
        if (sameDays && now.Day < previousEnd.Day)
            previousEnd = previousStart.AddDays(now.Day - 1);

        var analytics = await GetDashboardAnalyticsAsync(userId, start, start.AddMonths(1).AddDays(-1));
        var previous = await GetDashboardAnalyticsAsync(userId, previousStart, previousEnd);

        analytics.PreviousExpenses = previous.TotalExpenses;
        analytics.PreviousIncome = previous.TotalIncome;
        analytics.ComparedToSameDays = sameDays;
        analytics.PercentageChange = PercentChange(analytics.TotalExpenses, previous.TotalExpenses);
        analytics.IncomePercentageChange = PercentChange(analytics.TotalIncome, previous.TotalIncome);
        analytics.NetIncomePercentageChange = PercentChange(analytics.NetIncome, previous.NetIncome);
        analytics.Period = $"{start:MMM yyyy}";
        return analytics;
    }

    private static decimal PercentChange(decimal current, decimal previous)
        => previous == 0 ? 0 : (current - previous) / Math.Abs(previous) * 100;

    public async Task<List<DayRateDto>> GetDayRatesAsync(Guid userId, DateOnly startDate, DateOnly endDate)
    {
        ValidatePeriod(startDate, endDate, MaxDayRateDays);
        var user = await _userService.GetUserByIdAsync(userId)
            ?? throw new ArgumentException($"User with ID {userId} not found");

        var from = new DateTimeOffset(startDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var to = new DateTimeOffset(endDate.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var foreign = await _transactionRepository.GetQueryable()
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.TransactionDate >= from && t.TransactionDate < to
                        && t.Currency != user.DefaultCurrency)
            .Select(t => new { t.Currency, t.TransactionDate })
            .ToListAsync();

        var target = user.DefaultCurrency.ToString();
        var rates = new List<DayRateDto>();
        foreach (var (currency, day) in foreign
                     .Select(t => (t.Currency.ToString(), DateOnly.FromDateTime(t.TransactionDate.UtcDateTime)))
                     .Distinct()
                     .OrderBy(k => k.Item2)
                     .ThenBy(k => k.Item1, StringComparer.Ordinal))
        {
            var rate = (await _currencyRateService.GetRateOnAsync(currency, target, day))?.Rate
                ?? await _currencyRateService.GetExchangeRateAsync(currency, target);
            if (rate is > 0)
                rates.Add(new DayRateDto(day, currency, rate.Value));
        }
        return rates;
    }

    private static void ValidatePeriod(DateOnly start, DateOnly end, int maxDays = MaxReportDays)
    {
        if (end < start)
            throw new ArgumentException("End date must not be before start date.");
        if (end.DayNumber - start.DayNumber >= maxDays)
            throw new ArgumentException($"A report can cover at most {maxDays} days.");
    }

    /// <summary>Longest period for day rates: each day and currency is its own lookup, and the calendar shows one month.</summary>
    public const int MaxDayRateDays = 62;

    /// <summary>Longest period (in days) a single report may cover.</summary>
    public const int MaxReportDays = 366 * 5;

    public async Task<ReportDto> GetReportAsync(Guid userId, ReportQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidatePeriod(query.StartDate, query.EndDate);

        var user = await _userService.GetUserByIdAsync(userId)
            ?? throw new ArgumentException($"User with ID {userId} not found");
        var targetCurrency = user.DefaultCurrency.ToString();
        var timeZone = UserTimeZone.FindOrUtc(query.TimeZoneId);

        // Period and month boundaries are local midnights in the user's time zone, expressed in UTC
        // (Npgsql only accepts UTC offsets for timestamptz parameters). The end is exclusive.
        var monthStarts = MonthStartsInPeriod(query.StartDate, query.EndDate);
        var from = UserTimeZone.StartOfDayUtc(query.StartDate, timeZone);
        var to = UserTimeZone.StartOfDayUtc(query.EndDate.AddDays(1), timeZone);
        var monthBoundaries = monthStarts.Skip(1).Select(month => UserTimeZone.StartOfDayUtc(month, timeZone)).ToList();

        var transactions = _transactionRepository.GetQueryable()
            .AsNoTracking()
            .Where(t => t.UserId == userId
                        && t.TransactionDate >= from
                        && t.TransactionDate < to
                        && (t.Type == TransactionType.Expense || t.Type == TransactionType.Income));

        if (query.AccountId is int accountId)
            transactions = transactions.Where(t => t.AccountId == accountId);

        // Summed in the database: one row per month, currency, type and category comes back, not one per transaction.
        var groups = await transactions
            .Select(ReportRowProjection(monthBoundaries))
            .GroupBy(r => new { r.MonthIndex, r.Currency, r.Type, r.CategoryId, r.CategoryName, r.CategoryColor })
            .Select(g => new
            {
                g.Key.MonthIndex,
                g.Key.Currency,
                g.Key.Type,
                g.Key.CategoryId,
                g.Key.CategoryName,
                g.Key.CategoryColor,
                Amount = g.Sum(r => r.Amount),
                Count = g.Count()
            })
            .ToListAsync();

        // One rate per currency and month (the month's last day, or today for the current month), so a past
        // month's totals stay the same when rates move later
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var rates = new Dictionary<(CurrencyCode, int), decimal>();
        foreach (var key in groups.Select(g => (g.Currency, g.MonthIndex)).Distinct())
        {
            var monthEnd = monthStarts[key.MonthIndex].AddMonths(1).AddDays(-1);
            rates[key] = await GetRateAsync(key.Currency, targetCurrency, monthEnd < today ? monthEnd : today);
        }

        var items = groups
            .Select(g => new ReportItem(
                g.Amount * rates[(g.Currency, g.MonthIndex)], g.Count, g.Type, g.MonthIndex, g.CategoryId, g.CategoryName, g.CategoryColor))
            .ToList();

        var totalIncome = Math.Round(SumOf(items, TransactionType.Income), 2);
        var totalExpenses = Math.Round(SumOf(items, TransactionType.Expense), 2);

        return new ReportDto
        {
            StartDate = query.StartDate,
            EndDate = query.EndDate,
            TimeZone = timeZone.Id,
            Currency = targetCurrency,
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            NetIncome = totalIncome - totalExpenses,
            TransactionCount = items.Sum(i => i.Count),
            Months = BuildMonths(monthStarts, items),
            ExpenseCategories = BuildExpenseCategories(items, totalExpenses)
        };
    }

    private sealed class ReportRow
    {
        public int MonthIndex { get; set; }
        public decimal Amount { get; set; }
        public CurrencyCode Currency { get; set; }
        public TransactionType Type { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string CategoryColor { get; set; } = string.Empty;
    }

    private sealed record ReportItem(
        decimal Amount, int Count, TransactionType Type, int MonthIndex, int CategoryId, string CategoryName, string CategoryColor);

    /// <summary>
    /// Projects a transaction to a <see cref="ReportRow"/> whose MonthIndex is the position of its local month
    /// in the period. The index is a CASE over the month boundaries so the database can group by it;
    /// the user's time zone can't be applied in SQL portably.
    /// </summary>
    private static Expression<Func<Transaction, ReportRow>> ReportRowProjection(List<DateTimeOffset> monthBoundaries)
    {
        Expression<Func<Transaction, int, ReportRow>> template = (t, monthIndex) => new ReportRow
        {
            MonthIndex = monthIndex,
            Amount = t.Amount,
            Currency = t.Currency,
            Type = t.Type,
            CategoryId = t.CategoryId,
            CategoryName = t.Category.Name,
            CategoryColor = t.Category.Color
        };

        var transaction = template.Parameters[0];
        var transactionDate = Expression.Property(transaction, nameof(Transaction.TransactionDate));
        Expression monthIndex = Expression.Constant(monthBoundaries.Count);
        for (var i = monthBoundaries.Count - 1; i >= 0; i--)
        {
            monthIndex = Expression.Condition(
                Expression.LessThan(transactionDate, Expression.Constant(monthBoundaries[i])),
                Expression.Constant(i),
                monthIndex);
        }

        var body = new ParameterReplacer(template.Parameters[1], monthIndex).Visit(template.Body);
        return Expression.Lambda<Func<Transaction, ReportRow>>(body, transaction);
    }

    private sealed class ParameterReplacer(ParameterExpression parameter, Expression replacement) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node)
            => node == parameter ? replacement : base.VisitParameter(node);
    }

    /// <summary>
    /// Exchange rate to the report currency on <paramref name="day"/>; the latest rate when that day has none.
    /// A missing rate counts 1:1, as in <see cref="ICurrencyRateService.ConvertCurrencyAsync"/>.
    /// </summary>
    private async Task<decimal> GetRateAsync(CurrencyCode currency, string targetCurrency, DateOnly day)
    {
        if (currency.ToString() == targetCurrency)
            return 1m;
        var quote = await _currencyRateService.GetRateOnAsync(currency.ToString(), targetCurrency, day);
        if (quote != null)
            return quote.Rate;
        return await _currencyRateService.GetExchangeRateAsync(currency.ToString(), targetCurrency) ?? 1m;
    }

    private static decimal SumOf(IEnumerable<ReportItem> items, TransactionType type)
        => items.Where(i => i.Type == type).Sum(i => i.Amount);

    private static List<DateOnly> MonthStartsInPeriod(DateOnly start, DateOnly end)
    {
        var months = new List<DateOnly>();
        for (var month = new DateOnly(start.Year, start.Month, 1); month <= end; month = month.AddMonths(1))
            months.Add(month);
        return months;
    }

    private static List<ReportMonthDto> BuildMonths(List<DateOnly> monthStarts, List<ReportItem> items)
    {
        var itemsByMonth = items.ToLookup(i => i.MonthIndex);
        return monthStarts
            .Select((month, index) => new ReportMonthDto
            {
                Year = month.Year,
                Month = month.Month,
                TotalIncome = Math.Round(SumOf(itemsByMonth[index], TransactionType.Income), 2),
                TotalExpenses = Math.Round(SumOf(itemsByMonth[index], TransactionType.Expense), 2),
                TransactionCount = itemsByMonth[index].Sum(i => i.Count)
            })
            .ToList();
    }

    private static List<CategorySummaryDto> BuildExpenseCategories(List<ReportItem> items, decimal totalExpenses)
        => items
            .Where(i => i.Type == TransactionType.Expense)
            .GroupBy(i => new { i.CategoryId, i.CategoryName, i.CategoryColor })
            .Select(g =>
            {
                var total = Math.Round(g.Sum(i => i.Amount), 2);
                return new CategorySummaryDto
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.CategoryName,
                    CategoryColor = g.Key.CategoryColor,
                    TotalAmount = total,
                    TransactionCount = g.Sum(i => i.Count),
                    Percentage = totalExpenses > 0 ? Math.Round(total / totalExpenses * 100, 2) : 0
                };
            })
            .OrderByDescending(c => c.TotalAmount)
            .ToList();

    /// <summary>Converts at the rate of the transaction's own day, so past totals don't drift with today's rates.</summary>
    private async Task<decimal> ConvertAmountAsync(
        decimal amount,
        CurrencyCode currency,
        string targetCurrency,
        DateTimeOffset date,
        Dictionary<(CurrencyCode Currency, DateOnly Day), decimal?> rateCache)
    {
        if (currency.ToString() == targetCurrency)
            return amount;

        var day = DateOnly.FromDateTime(date.UtcDateTime);
        var cacheKey = (currency, day);
        if (!rateCache.TryGetValue(cacheKey, out var cachedRate))
        {
            var quote = await _currencyRateService.GetRateOnAsync(currency.ToString(), targetCurrency, day);
            cachedRate = quote?.Rate;
            rateCache[cacheKey] = cachedRate;
        }

        if (cachedRate.HasValue)
            return Math.Round(amount * cachedRate.Value, 2);

        return await _currencyRateService.ConvertCurrencyAsync(amount, currency.ToString(), targetCurrency);
    }
}
