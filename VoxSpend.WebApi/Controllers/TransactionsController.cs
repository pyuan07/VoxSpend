using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Filters;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Models.Responses;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.WebApi.Controllers
{
    [ApiController]
    [Route("api/transactions")]
    [Authorize]
    [Produces("application/json")]
    public class TransactionsController : ControllerBase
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
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (userId == null)
                {
                    return Unauthorized(ApiResponse<object>.IsError("Unauthorized"));
                }

                // Build filter using the specification pattern
                var filter = new TransactionFilterSpecification(new Guid(userId))
                    .WithDateRange(startDate, endDate)
                    .WithCategories(categoryIds)
                    .WithSearchTerm(searchTerm)
                    .WithSorting(sortBy, sortDescending)
                    .WithPaging(page, pageSize);
                
                var pagedResult = await _TransactionService.GetTransactionsAsync(filter);
                
                return Ok(ApiResponse<PagedResult<TransactionDto>>.IsSuccess(pagedResult));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.IsError($"Error retrieving Transactions: {ex.Message}"));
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
                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
                var Transaction = await _TransactionService.GetTransactionByIdAsync(id, userId);
                
                if (Transaction == null) return NotFound(ApiResponse<object>.IsError("Transaction not found"));
                
                return Ok(ApiResponse<object>.IsSuccess(Transaction, "Transaction retrieved successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.IsError($"Error retrieving Transaction: {ex.Message}"));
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
                    return BadRequest(ApiResponse<object>.IsError("Invalid model state", validationErrors: ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);

                var createdTransaction = await _TransactionService.CreateTransactionAsync(createTransactionDto, userId);
                
                return CreatedAtAction(
                    nameof(GetTransaction),
                    new { id = createdTransaction.Id },
                    ApiResponse<object>.IsSuccess(createdTransaction, "Transaction created successfully")
                );
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.IsError($"Error creating Transaction: {ex.Message}"));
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
                    return BadRequest(ApiResponse<object>.IsError("Invalid model state", validationErrors: ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);

                var createdTransactions = await _TransactionService.CreateTransactionByBatchAsync(createTransactionDtos, userId);
                
                return StatusCode(
                    StatusCodes.Status201Created,
                    ApiResponse<object>.IsSuccess(createdTransactions, "Transactions created successfully")
                );
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.IsError($"Error creating transactions: {ex.Message}"));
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
                    return BadRequest(ApiResponse<object>.IsError("Invalid model state", validationErrors: ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
                var updatedTransaction = await _TransactionService.UpdateTransactionAsync(id, updateTransactionDto, userId);
                
                if (updatedTransaction == null) return NotFound(ApiResponse<object>.IsError("Transaction not found"));
                
                return Ok(ApiResponse<object>.IsSuccess(updatedTransaction, "Transaction updated successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.IsError($"Error updating Transaction: {ex.Message}"));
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
                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
                var result = await _TransactionService.DeleteTransactionAsync(id, userId);
                
                if (!result) return NotFound(ApiResponse<object>.IsError("Transaction not found"));
                
                return Ok(ApiResponse.IsSuccess("Transaction deleted successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.IsError($"Error deleting Transaction: {ex.Message}"));
            }
        }
        
        /// <summary>
        /// Get Transaction summary by category or time period
        /// </summary>
        [HttpGet("summary")]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetTransactionSummary(
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate,
            [FromQuery] string groupBy = "category")
        {
            try
            {
                var userId = new Guid(_authService.GetUserIdFromToken(User.Identity.Name));
                
                if (groupBy.ToLower() == "category")
                {
                    var categorySummary = await _TransactionService.GetTransactionSummaryByCategoryAsync(userId, startDate, endDate);
                    return Ok(ApiResponse<object>.IsSuccess(categorySummary));
                }
                else
                {
                    var timeSummary = await _TransactionService.GetTransactionSummaryByTimeAsync(userId, startDate, endDate, groupBy);
                    return Ok(ApiResponse<object>.IsSuccess(timeSummary));
                }
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.IsError($"Error getting Transaction summary: {ex.Message}"));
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
                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
                
                // Default to last 6 months if no dates provided
                startDate ??= DateTime.UtcNow.AddMonths(-6);
                endDate ??= DateTime.UtcNow;

                var analytics = await _TransactionService.GetDashboardAnalyticsAsync(userId, startDate.Value, endDate.Value);
                
                return Ok(ApiResponse<object>.IsSuccess(analytics));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.IsError($"Error getting dashboard analytics: {ex.Message}"));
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
                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
                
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
                return BadRequest(ApiResponse<object>.IsError($"Error exporting transactions: {ex.Message}"));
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
                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
                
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
                return BadRequest(ApiResponse<object>.IsError($"Error exporting transactions: {ex.Message}"));
            }
        }
    }
} 