using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces;

public interface ITransactionAnalyticsService
{
    Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(Guid userId, DateTime startDate, DateTime endDate);

    /// <summary>
    /// A calendar month's figures compared with the month before. The current month is compared with the
    /// same days of the previous one, so its first days aren't measured against a whole month.
    /// <paramref name="today"/> is the user's local date (transactions are stored under it); UTC when not given.
    /// </summary>
    Task<DashboardAnalyticsDto> GetMonthlyAnalyticsAsync(Guid userId, int year, int month, DateOnly? today = null);

    /// <summary>
    /// The rate to the user's report currency for every (day, foreign currency) they have transactions in.
    /// Days are UTC, as on the dashboard; pairs without a known rate are left out.
    /// </summary>
    /// <exception cref="ArgumentException">The period is reversed or longer than the allowed maximum, or the user does not exist.</exception>
    Task<List<DayRateDto>> GetDayRatesAsync(Guid userId, DateOnly startDate, DateOnly endDate);

    Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate);
    Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily");

    /// <summary>
    /// Builds an income/expense report for the user's transactions in the given period,
    /// with totals, a per-month series and an expense-by-category breakdown, all in the user's default currency.
    /// </summary>
    /// <exception cref="ArgumentException">The period is reversed or longer than the allowed maximum, or the user does not exist.</exception>
    Task<ReportDto> GetReportAsync(Guid userId, ReportQuery query);
}
