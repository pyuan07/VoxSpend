using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Enums;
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
        [FromQuery] TransactionType? type = null,
        [FromQuery] int? accountId = null,
        [FromQuery] int? tagId = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string sortBy = "date",
        [FromQuery] bool sortDescending = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        var filter = new TransactionFilterSpecification(userId)
            .WithDateRange(startDate, endDate)
            .WithCategories(categoryIds)
            .WithType(type)
            .WithAccount(accountId)
            .WithTag(tagId)
            .WithSearchTerm(searchTerm)
            .WithSorting(sortBy, sortDescending)
            .WithPaging(page, pageSize);

        var pagedResult = await _transactionService.GetTransactionsAsync(filter);
        return SuccessResponse(pagedResult);
    }

    /// <summary>Totals for everything the list filters match (same filters as GET /transactions, no paging).</summary>
    [HttpGet("totals")]
    public async Task<IActionResult> GetTransactionTotals(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] List<int>? categoryIds = null,
        [FromQuery] TransactionType? type = null,
        [FromQuery] int? accountId = null,
        [FromQuery] int? tagId = null,
        [FromQuery] string? searchTerm = null)
    {
        var filter = new TransactionFilterSpecification(GetCurrentUserId())
            .WithDateRange(startDate, endDate)
            .WithCategories(categoryIds)
            .WithType(type)
            .WithAccount(accountId)
            .WithTag(tagId)
            .WithSearchTerm(searchTerm);

        return SuccessResponse(await _transactionService.GetTotalsAsync(filter));
    }

    /// <summary>Transactions in a foreign currency whose amount was applied to the account 1:1, for review.</summary>
    [HttpGet("currency-review")]
    public async Task<IActionResult> GetCurrencyReview()
    {
        return SuccessResponse(await _transactionService.FindCurrencyMismatchesAsync(GetCurrentUserId()));
    }

    public record CurrencyReviewFixRequest(List<long> TransactionIds);

    /// <summary>Converts the given reviewed transactions at their day's rate and corrects the balances.</summary>
    [HttpPost("currency-review/fix")]
    public async Task<IActionResult> FixCurrencyReview([FromBody] CurrencyReviewFixRequest request)
    {
        if (request?.TransactionIds == null || request.TransactionIds.Count == 0)
            return ErrorResponse("No transactions selected");
        var fixedCount = await _transactionService.FixCurrencyMismatchesAsync(GetCurrentUserId(), request.TransactionIds);
        return SuccessResponse(new { Fixed = fixedCount });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTransaction(long id)
    {
        var userId = GetCurrentUserId();
        var transaction = await _transactionService.GetTransactionByIdAsync(id, userId);
        if (transaction == null) return NotFoundResponse("Transaction not found");
        return SuccessResponse(transaction.ToDto(), "Transaction retrieved successfully");
    }

    [HttpPost]
    public async Task<IActionResult> CreateTransaction([FromBody] CreateTransactionDto createTransactionDto)
    {
        var userId = GetCurrentUserId();
        var createdTransaction = await _transactionService.CreateTransactionAsync(createTransactionDto, userId);
        return CreatedAtAction(
            nameof(GetTransaction),
            new { id = createdTransaction.Id },
            ApiResponse<TransactionDto>.IsSuccess(createdTransaction.ToDto(), "Transaction created successfully"));
    }

    [HttpPost("batch")]
    public async Task<IActionResult> CreateTransactionBatch([FromBody] IEnumerable<CreateTransactionDto> createTransactionDtos)
    {
        var userId = GetCurrentUserId();
        var createdTransactions = await _transactionService.CreateTransactionByBatchAsync(createTransactionDtos, userId);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<List<TransactionDto>>.IsSuccess(createdTransactions.Select(t => t.ToDto()).ToList(), "Transactions created successfully"));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTransaction(long id, [FromBody] UpdateTransactionDto updateTransactionDto)
    {
        var userId = GetCurrentUserId();
        var updatedTransaction = await _transactionService.UpdateTransactionAsync(id, updateTransactionDto, userId);
        if (updatedTransaction == null) return NotFoundResponse("Transaction not found");
        return SuccessResponse(updatedTransaction.ToDto(), "Transaction updated successfully");
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTransaction(long id)
    {
        var userId = GetCurrentUserId();
        var result = await _transactionService.DeleteTransactionAsync(id, userId);
        if (!result) return NotFoundResponse("Transaction not found");
        return SuccessResponse("Transaction deleted successfully");
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetTransactionSummary(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] string groupBy = "category")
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

    [HttpGet("analytics/dashboard")]
    public async Task<IActionResult> GetDashboardAnalytics(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var utcStart = startDate?.Date ?? DateTime.UtcNow.AddMonths(-6).Date;
        var utcEnd = endDate?.Date ?? DateTime.UtcNow.Date;
        var analytics = await _analyticsService.GetDashboardAnalyticsAsync(userId, utcStart, utcEnd);
        return SuccessResponse(analytics);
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
        var userId = GetCurrentUserId();
        var report = await _analyticsService.GetReportAsync(
            userId, new ReportQuery(startDate, endDate, accountId, timeZone));
        return SuccessResponse(report);
    }

    /// <summary>
    /// The exchange rate to the user's report currency for each day and foreign currency they have
    /// transactions in, so the calendar can add up days with several currencies.
    /// </summary>
    [HttpGet("analytics/day-rates")]
    public async Task<IActionResult> GetDayRates([FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate)
    {
        return SuccessResponse(await _analyticsService.GetDayRatesAsync(GetCurrentUserId(), startDate, endDate));
    }

    [HttpGet("analytics/monthly")]
    public async Task<IActionResult> GetMonthlyAnalytics(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] DateOnly? today = null)
    {
        var userId = GetCurrentUserId();
        var analytics = await _analyticsService.GetMonthlyAnalyticsAsync(userId, year, month, today);
        return SuccessResponse(analytics);
    }

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportTransactionsCsv(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] List<int>? categoryIds = null,
        [FromQuery] TransactionType? type = null,
        [FromQuery] int? accountId = null,
        [FromQuery] int? tagId = null,
        [FromQuery] string? searchTerm = null)
    {
        var userId = GetCurrentUserId();
        var filter = new TransactionFilterSpecification(userId)
            .WithDateRange(startDate, endDate)
            .WithCategories(categoryIds)
            .WithType(type)
            .WithAccount(accountId)
            .WithTag(tagId)
            .WithSearchTerm(searchTerm);

        var csvContent = await _transactionService.ExportTransactionsToCsvAsync(filter);
        var fileName = $"transactions_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
        return File(System.Text.Encoding.UTF8.GetBytes(csvContent), "text/csv", fileName);
    }
}
