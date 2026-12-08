using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Filters;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Controllers;

[Route("api/transactions")]
[Produces("application/json")]
[ApiController]
[Authorize]
[EnableRateLimiting("ApiPolicy")]
public class TransactionsController : BaseController
{
    private readonly ITransactionService _transactionService;
    private readonly ITransactionAnalyticsService _analyticsService;

    public TransactionsController(
        ITransactionService transactionService,
        ITransactionAnalyticsService analyticsService)
    {
        _transactionService = transactionService ?? throw new ArgumentNullException(nameof(transactionService));
        _analyticsService = analyticsService ?? throw new ArgumentNullException(nameof(analyticsService));
    }

    [HttpGet]
    public async Task<IActionResult> GetTransactions(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] List<int>? categoryIds = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string sortBy = "date",
        [FromQuery] bool sortDescending = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = GetCurrentUserId();
            var filter = new TransactionFilterSpecification(userId)
                .WithDateRange(startDate, endDate)
                .WithCategories(categoryIds)
                .WithSearchTerm(searchTerm)
                .WithSorting(sortBy, sortDescending)
                .WithPaging(page, pageSize);

            var pagedResult = await _transactionService.GetTransactionsAsync(filter);
            return SuccessResponse(pagedResult);
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error retrieving transactions");
        }
    }

    /// <summary>Totals for everything the list filters match (same filters as GET /transactions, no paging).</summary>
    [HttpGet("totals")]
    public async Task<IActionResult> GetTransactionTotals(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] List<int>? categoryIds = null,
        [FromQuery] string? searchTerm = null)
    {
        try
        {
            var filter = new TransactionFilterSpecification(GetCurrentUserId())
                .WithDateRange(startDate, endDate)
                .WithCategories(categoryIds)
                .WithSearchTerm(searchTerm);

            return SuccessResponse(await _transactionService.GetTotalsAsync(filter));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error getting transaction totals");
        }
    }

    /// <summary>Transactions in a foreign currency whose amount was applied to the account 1:1, for review.</summary>
    [HttpGet("currency-review")]
    public async Task<IActionResult> GetCurrencyReview()
    {
        try
        {
            return SuccessResponse(await _transactionService.FindCurrencyMismatchesAsync(GetCurrentUserId()));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error finding currency mismatches");
        }
    }

    public record CurrencyReviewFixRequest(List<long> TransactionIds);

    /// <summary>Converts the given reviewed transactions at their day's rate and corrects the balances.</summary>
    [HttpPost("currency-review/fix")]
    public async Task<IActionResult> FixCurrencyReview([FromBody] CurrencyReviewFixRequest request)
    {
        if (request?.TransactionIds == null || request.TransactionIds.Count == 0)
            return ErrorResponse("No transactions selected");
        try
        {
            var fixedCount = await _transactionService.FixCurrencyMismatchesAsync(GetCurrentUserId(), request.TransactionIds);
            return SuccessResponse(new { Fixed = fixedCount });
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error fixing currency mismatches");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTransaction(long id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var transaction = await _transactionService.GetTransactionByIdAsync(id, userId);
            if (transaction == null) return NotFoundResponse("Transaction not found");
            return SuccessResponse(transaction, "Transaction retrieved successfully");
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error retrieving transaction");
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateTransaction([FromBody] CreateTransactionDto createTransactionDto)
    {
        try
        {
            if (!ModelState.IsValid) return ValidationErrorResponse();
            var userId = GetCurrentUserId();
            var createdTransaction = await _transactionService.CreateTransactionAsync(createTransactionDto, userId);
            return CreatedAtAction(
                nameof(GetTransaction),
                new { id = createdTransaction.Id },
                ApiResponse<TransactionDto>.IsSuccess(createdTransaction.ToDto(), "Transaction created successfully"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error creating transaction");
        }
    }

    [HttpPost("batch")]
    public async Task<IActionResult> CreateTransactionBatch([FromBody] IEnumerable<CreateTransactionDto> createTransactionDtos)
    {
        try
        {
            if (!ModelState.IsValid) return ValidationErrorResponse();
            var userId = GetCurrentUserId();
            var createdTransactions = await _transactionService.CreateTransactionByBatchAsync(createTransactionDtos, userId);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<List<TransactionDto>>.IsSuccess(createdTransactions.Select(t => t.ToDto()).ToList(), "Transactions created successfully"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error creating transactions");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTransaction(long id, [FromBody] UpdateTransactionDto updateTransactionDto)
    {
        try
        {
            if (!ModelState.IsValid) return ValidationErrorResponse();
            var userId = GetCurrentUserId();
            var updatedTransaction = await _transactionService.UpdateTransactionAsync(id, updateTransactionDto, userId);
            if (updatedTransaction == null) return NotFoundResponse("Transaction not found");
            return SuccessResponse(updatedTransaction, "Transaction updated successfully");
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error updating transaction");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTransaction(long id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _transactionService.DeleteTransactionAsync(id, userId);
            if (!result) return NotFoundResponse("Transaction not found");
            return SuccessResponse("Transaction deleted successfully");
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error deleting transaction");
        }
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetTransactionSummary(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] string groupBy = "category")
    {
        try
        {
            var userId = GetCurrentUserId();
            if (groupBy.Equals("category", StringComparison.OrdinalIgnoreCase))
            {
                var result = await _analyticsService.GetTransactionSummaryByCategoryAsync(userId, startDate, endDate);
                return SuccessResponse(result);
            }
            else
            {
                var result = await _analyticsService.GetTransactionSummaryByTimeAsync(userId, startDate, endDate, groupBy);
                return SuccessResponse(result);
            }
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error getting transaction summary");
        }
    }

    [HttpGet("analytics/dashboard")]
    public async Task<IActionResult> GetDashboardAnalytics(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var utcStart = startDate?.Date ?? DateTime.UtcNow.AddMonths(-6).Date;
            var utcEnd = endDate?.Date ?? DateTime.UtcNow.Date;
            var analytics = await _analyticsService.GetDashboardAnalyticsAsync(userId, utcStart, utcEnd);
            return SuccessResponse(analytics);
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error getting dashboard analytics");
        }
    }

    /// <summary>
    /// Income/expense report for the current user. Dates are calendar days (yyyy-MM-dd, inclusive)
    /// in <paramref name="timeZone"/> (IANA or Windows id; UTC if missing or unknown).
    /// </summary>
    [HttpGet("analytics/report")]
    public async Task<IActionResult> GetReport(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        [FromQuery] int? accountId = null,
        [FromQuery] string? timeZone = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var report = await _analyticsService.GetReportAsync(
                userId, new ReportQuery(startDate, endDate, accountId, timeZone));
            return SuccessResponse(report);
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error getting report");
        }
    }

    [HttpGet("analytics/monthly")]
    public async Task<IActionResult> GetMonthlyAnalytics(
        [FromQuery] int year,
        [FromQuery] int month)
    {
        try
        {
            var userId = GetCurrentUserId();
            var startDate = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = startDate.AddMonths(1).AddDays(-1).Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            var prevStart = startDate.AddMonths(-1);
            var prevEnd = prevStart.AddMonths(1).AddDays(-1).Date.AddHours(23).AddMinutes(59).AddSeconds(59);

            var analytics = await _analyticsService.GetDashboardAnalyticsAsync(userId, startDate, endDate);
            var prevAnalytics = await _analyticsService.GetDashboardAnalyticsAsync(userId, prevStart, prevEnd);

            analytics.PercentageChange = prevAnalytics.TotalExpenses > 0
                ? ((analytics.TotalExpenses - prevAnalytics.TotalExpenses) / prevAnalytics.TotalExpenses) * 100
                : 0;
            analytics.IncomePercentageChange = prevAnalytics.TotalIncome > 0
                ? ((analytics.TotalIncome - prevAnalytics.TotalIncome) / prevAnalytics.TotalIncome) * 100
                : 0;
            analytics.NetIncomePercentageChange = prevAnalytics.NetIncome != 0
                ? ((analytics.NetIncome - prevAnalytics.NetIncome) / Math.Abs(prevAnalytics.NetIncome)) * 100
                : 0;
            analytics.Period = $"{startDate:MMM yyyy}";

            return SuccessResponse(analytics);
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error getting monthly analytics");
        }
    }

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportTransactionsCsv(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] List<int>? categoryIds = null,
        [FromQuery] string? searchTerm = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var filter = new TransactionFilterSpecification(userId)
                .WithDateRange(startDate, endDate)
                .WithCategories(categoryIds)
                .WithSearchTerm(searchTerm);

            var csvContent = await _transactionService.ExportTransactionsToCsvAsync(filter);
            var fileName = $"transactions_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
            return File(System.Text.Encoding.UTF8.GetBytes(csvContent), "text/csv", fileName);
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error exporting transactions");
        }
    }

    [HttpGet("export/excel")]
    public async Task<IActionResult> ExportTransactionsExcel(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] List<int>? categoryIds = null,
        [FromQuery] string? searchTerm = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var filter = new TransactionFilterSpecification(userId)
                .WithDateRange(startDate, endDate)
                .WithCategories(categoryIds)
                .WithSearchTerm(searchTerm);

            var excelContent = await _transactionService.ExportTransactionsToExcelAsync(filter);
            var fileName = $"transactions_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
            return File(excelContent, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Error exporting transactions");
        }
    }
}
