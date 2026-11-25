using VoxSpend.Core.Dtos;

namespace VoxSpend.Core.Interfaces;

public interface ITransactionAnalyticsService
{
    Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(Guid userId, DateTime startDate, DateTime endDate);
    Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate);
    Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily");

    /// <summary>
    /// Builds an income/expense report for the user's transactions in the given period,
    /// with totals, a per-month series and an expense-by-category breakdown, all in the user's default currency.
    /// </summary>
    /// <exception cref="ArgumentException">The period is reversed or longer than the allowed maximum, or the user does not exist.</exception>
    Task<ReportDto> GetReportAsync(Guid userId, ReportQuery query);
}
