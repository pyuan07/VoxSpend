using VoxSpend.Core.Dtos;

namespace VoxSpend.Core.Interfaces;

public interface ITransactionAnalyticsService
{
    Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(Guid userId, DateTime startDate, DateTime endDate);
    Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate);
    Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily");
}
