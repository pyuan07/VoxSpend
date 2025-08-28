using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Dtos;
using VoxSpend.Data.Filters;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Models.Responses;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.WebApi.Controllers
{
    [Route("api/transactions")]
    [Produces("application/json")]
    [ApiController]
    [Authorize]
    [EnableRateLimiting("ApiPolicy")]
    public class TransactionsController : BaseController
    {
        private readonly ITransactionService _TransactionService;
        private readonly IAuthService _authService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IMapper mapper;

        public TransactionsController(
            ITransactionService TransactionService, 
            IAuthService authService,
            IHttpContextAccessor httpContextAccessor,
            IMapper mapper)
        {
            _TransactionService = TransactionService ?? throw new ArgumentNullException(nameof(TransactionService));
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
            this.mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }
        
        /// <summary>
        /// Get Transactions with filtering, sorting, and pagination
        /// </summary>
        /// <param name="startDate">Filter by start date</param>
        /// <param name="endDate">Filter by end date</param>
        /// <param name="categoryIds">Filter by one or more category IDs</param>
        /// <param name="searchTerm">Search term to filter Transactions</param>
        /// <param name="sortBy">Field to sort by (date, amount, category, description)</param>
        /// <param name="sortDescending">Whether to sort in descending order</param>
        /// <param name="page">Page number (1-based)</param>
        /// <param name="pageSize">Number of items per page</param>
        /// <returns>Paged list of Transactions</returns>
        [HttpGet]
        public async Task<IActionResult> GetTransactions(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] List<int> categoryIds = null,
            [FromQuery] string searchTerm = null,
            [FromQuery] string sortBy = "date",
            [FromQuery] bool sortDescending = true,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = GetCurrentUserId();

                // Build filter using the specification pattern
                var filter = new TransactionFilterSpecification(userId)
                    .WithDateRange(startDate, endDate)
                    .WithCategories(categoryIds)
                    .WithSearchTerm(searchTerm)
                    .WithSorting(sortBy, sortDescending)
                    .WithPaging(page, pageSize);
                
                var pagedResult = await _TransactionService.GetTransactionsAsync(filter);
                
                return SuccessResponse(pagedResult);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error retrieving transactions");
            }
        }
        
        /// <summary>
        /// Get a specific Transaction by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTransaction(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var Transaction = await _TransactionService.GetTransactionByIdAsync(id, userId);
                
                if (Transaction == null) return NotFoundResponse("Transaction not found");
                
                return SuccessResponse(Transaction, "Transaction retrieved successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error retrieving transaction");
            }
        }
        
        /// <summary>
        /// Create a new Transaction
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateTransaction([FromBody] CreateTransactionDto createTransactionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationErrorResponse();

                var userId = GetCurrentUserId();
                var createdTransaction = await _TransactionService.CreateTransactionAsync(createTransactionDto, userId);
                
                return CreatedAtAction(
                    nameof(GetTransaction),
                    new { id = createdTransaction.Id },
                    SuccessResponse(createdTransaction, "Transaction created successfully")
                );
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error creating transaction");
            }
        }
        
        /// <summary>
        /// Create multiple transactions in a batch operation
        /// </summary>
        [HttpPost("batch")]
        public async Task<IActionResult> CreateTransactionBatch([FromBody] IEnumerable<CreateTransactionDto> createTransactionDtos)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationErrorResponse();

                var userId = GetCurrentUserId();

                var createdTransactions = await _TransactionService.CreateTransactionByBatchAsync(createTransactionDtos, userId);
                
                return StatusCode(
                    StatusCodes.Status201Created,
                    SuccessResponse(createdTransactions, "Transactions created successfully")
                );
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error creating transactions");
            }
        }
        
        /// <summary>
        /// Update an existing Transaction
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTransaction(long id, [FromBody] UpdateTransactionDto updateTransactionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationErrorResponse();

                var userId = GetCurrentUserId();
                var updatedTransaction = await _TransactionService.UpdateTransactionAsync(id, updateTransactionDto, userId);
                
                if (updatedTransaction == null) return NotFoundResponse("Transaction not found");
                
                return SuccessResponse(updatedTransaction, "Transaction updated successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error updating transaction");
            }
        }
        
        /// <summary>
        /// Delete an Transaction
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTransaction(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _TransactionService.DeleteTransactionAsync(id, userId);
                
                if (!result) return NotFoundResponse("Transaction not found");
                
                return SuccessResponse("Transaction deleted successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error deleting transaction");
            }
        }
        
        /// <summary>
        /// Get Transaction summary by category or time period
        /// </summary>
        [HttpGet("summary")]
        public async Task<IActionResult> GetTransactionSummary(
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate,
            [FromQuery] string groupBy = "category")
        {
            try
            {
                var userId = GetCurrentUserId();
                
                if (groupBy.ToLower() == "category")
                {
                    var categorySummary = await _TransactionService.GetTransactionSummaryByCategoryAsync(userId, startDate, endDate);
                    return SuccessResponse(categorySummary);
                }
                else
                {
                    var timeSummary = await _TransactionService.GetTransactionSummaryByTimeAsync(userId, startDate, endDate, groupBy);
                    return SuccessResponse(timeSummary);
                }
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error getting transaction summary");
            }
        }

        /// <summary>
        /// Get comprehensive dashboard analytics
        /// </summary>
        [HttpGet("analytics/dashboard")]
        public async Task<IActionResult> GetDashboardAnalytics(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                
                // Default to last 6 months if no dates provided, ensure UTC
                var utcStartDate = startDate?.Date ?? DateTime.UtcNow.AddMonths(-6).Date;
                var utcEndDate = endDate?.Date ?? DateTime.UtcNow.Date;

                var analytics = await _TransactionService.GetDashboardAnalyticsAsync(userId, utcStartDate, utcEndDate);
                
                return SuccessResponse(analytics);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error getting dashboard analytics");
            }
        }

        /// <summary>
        /// Get monthly dashboard analytics for a specific month
        /// </summary>
        [HttpGet("analytics/monthly")]
        public async Task<IActionResult> GetMonthlyAnalytics(
            [FromQuery] int year,
            [FromQuery] int month)
        {
            try
            {
                var userId = GetCurrentUserId();
                
                // Calculate start and end dates for the specified month
                var startDate = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
                var endDate = startDate.AddMonths(1).AddDays(-1).Date.AddHours(23).AddMinutes(59).AddSeconds(59);

                // Calculate previous month for comparison
                var previousMonthStart = startDate.AddMonths(-1);
                var previousMonthEnd = previousMonthStart.AddMonths(1).AddDays(-1).Date.AddHours(23).AddMinutes(59).AddSeconds(59);

                // Get analytics for current month
                var analytics = await _TransactionService.GetDashboardAnalyticsAsync(userId, startDate, endDate);
                
                // Get previous month analytics for percentage calculation
                var previousMonthAnalytics = await _TransactionService.GetDashboardAnalyticsAsync(userId, previousMonthStart, previousMonthEnd);
                
                // Calculate percentage changes
                var expensePercentageChange = previousMonthAnalytics.TotalExpenses > 0 
                    ? ((analytics.TotalExpenses - previousMonthAnalytics.TotalExpenses) / previousMonthAnalytics.TotalExpenses) * 100 
                    : 0;

                var incomePercentageChange = previousMonthAnalytics.TotalIncome > 0 
                    ? ((analytics.TotalIncome - previousMonthAnalytics.TotalIncome) / previousMonthAnalytics.TotalIncome) * 100 
                    : 0;

                var netIncomePercentageChange = previousMonthAnalytics.NetIncome != 0 
                    ? ((analytics.NetIncome - previousMonthAnalytics.NetIncome) / Math.Abs(previousMonthAnalytics.NetIncome)) * 100 
                    : 0;

                // Update analytics with correct percentage changes
                analytics.PercentageChange = expensePercentageChange;
                analytics.IncomePercentageChange = incomePercentageChange;
                analytics.NetIncomePercentageChange = netIncomePercentageChange;
                analytics.Period = $"{startDate:MMM yyyy}";
                
                return SuccessResponse(analytics);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error getting monthly analytics");
            }
        }


        /// <summary>
        /// Export transactions to CSV
        /// </summary>
        [HttpGet("export/csv")]
        public async Task<IActionResult> ExportTransactionsCsv(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] List<int> categoryIds = null,
            [FromQuery] string searchTerm = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                
                var filter = new TransactionFilterSpecification(userId)
                    .WithDateRange(startDate, endDate)
                    .WithCategories(categoryIds)
                    .WithSearchTerm(searchTerm);

                var csvContent = await _TransactionService.ExportTransactionsToCsvAsync(filter);
                var fileName = $"transactions_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
                
                return File(System.Text.Encoding.UTF8.GetBytes(csvContent), "text/csv", fileName);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error exporting transactions");
            }
        }

        /// <summary>
        /// Export transactions to Excel
        /// </summary>
        [HttpGet("export/excel")]
        public async Task<IActionResult> ExportTransactionsExcel(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] List<int> categoryIds = null,
            [FromQuery] string searchTerm = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                
                var filter = new TransactionFilterSpecification(userId)
                    .WithDateRange(startDate, endDate)
                    .WithCategories(categoryIds)
                    .WithSearchTerm(searchTerm);

                var excelContent = await _TransactionService.ExportTransactionsToExcelAsync(filter);
                var fileName = $"transactions_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
                
                return File(excelContent, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error exporting transactions");
            }
        }
    }
} 