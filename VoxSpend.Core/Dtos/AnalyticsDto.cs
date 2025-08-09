using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Dtos;

public class DashboardAnalyticsDto
{
    public decimal TotalExpenses { get; set; }
    public decimal TotalIncome { get; set; }
    public decimal NetIncome { get; set; }
    public int TransactionCount { get; set; }
    public decimal PercentageChange { get; set; }
    public string Period { get; set; }
    public List<MonthlySummaryDto> MonthlyTrends { get; set; } = new();
    public List<CategorySummaryDto> CategoryBreakdown { get; set; } = new();
    public List<TransactionDto> RecentTransactions { get; set; } = new();
}

public class MonthlySummaryDto
{
    public string Month { get; set; }
    public int Year { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal TotalIncome { get; set; }
    public int TransactionCount { get; set; }
}

public class CategorySummaryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; }
    public string CategoryColor { get; set; }
    public decimal TotalAmount { get; set; }
    public int TransactionCount { get; set; }
    public decimal Percentage { get; set; }
}