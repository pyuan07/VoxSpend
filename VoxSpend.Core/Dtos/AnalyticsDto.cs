namespace VoxSpend.Core.DTOs;

public class DashboardAnalyticsDto
{
    public decimal TotalExpenses { get; set; }
    public decimal TotalIncome { get; set; }
    public decimal NetIncome { get; set; }
    public int TransactionCount { get; set; }
    public decimal PercentageChange { get; set; } // Expense percentage change
    public decimal IncomePercentageChange { get; set; } // Income percentage change
    public decimal NetIncomePercentageChange { get; set; } // Net income percentage change

    /// <summary>Totals of the period compared with (monthly analytics only).</summary>
    public decimal PreviousExpenses { get; set; }
    public decimal PreviousIncome { get; set; }

    /// <summary>True when the current month is compared with the same days of last month, not all of it.</summary>
    public bool ComparedToSameDays { get; set; }

    public string Period { get; set; } = string.Empty;
    public List<MonthlySummaryDto> MonthlyTrends { get; set; } = new();
    public List<CategorySummaryDto> CategoryBreakdown { get; set; } = new();
    public List<TransactionDto> RecentTransactions { get; set; } = new();
    
    /// <summary>
    /// Currency code for all amounts in this response (user's default currency)
    /// </summary>
    public string Currency { get; set; } = string.Empty;
}

/// <summary>1 unit of <paramref name="Currency"/> = <paramref name="Rate"/> units of the report currency on <paramref name="Date"/> (UTC).</summary>
public sealed record DayRateDto(DateOnly Date, string Currency, decimal Rate);

public class MonthlySummaryDto
{
    public string Month { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal TotalIncome { get; set; }
    public int TransactionCount { get; set; }
}

public class CategorySummaryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int TransactionCount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Parameters for <see cref="Interfaces.ITransactionAnalyticsService.GetReportAsync"/>.
/// Dates are calendar days in <see cref="TimeZoneId"/>; both ends are inclusive.
/// </summary>
/// <param name="StartDate">First day of the period.</param>
/// <param name="EndDate">Last day of the period (inclusive).</param>
/// <param name="AccountId">Only include transactions of this account when set.</param>
/// <param name="TimeZoneId">IANA or Windows time zone id of the user; UTC when missing or unknown.</param>
public sealed record ReportQuery(DateOnly StartDate, DateOnly EndDate, int? AccountId = null, string? TimeZoneId = null);

/// <summary>
/// Income/expense report for a period. All amounts are converted to <see cref="Currency"/>
/// (the user's default currency). Transfers between accounts are not counted.
/// </summary>
public class ReportDto
{
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    /// <summary>Time zone the period boundaries and months were computed in.</summary>
    public string TimeZone { get; set; } = "UTC";

    public string Currency { get; set; } = string.Empty;
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetIncome { get; set; }
    public int TransactionCount { get; set; }

    /// <summary>One entry per calendar month in the period, including months without transactions.</summary>
    public List<ReportMonthDto> Months { get; set; } = new();

    /// <summary>Expense totals per category, largest first.</summary>
    public List<CategorySummaryDto> ExpenseCategories { get; set; } = new();
}

public class ReportMonthDto
{
    public int Year { get; set; }

    /// <summary>Month number, 1-12.</summary>
    public int Month { get; set; }

    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public int TransactionCount { get; set; }
}