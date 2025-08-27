using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.Data.Enums;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Controller for managing recurring transactions
    /// </summary>
    [Route("api/recurring-transactions")]
    [Produces("application/json")]
    public class RecurringTransactionsController : BaseController
    {
        private readonly IRecurringTransactionService _recurringTransactionService;

        public RecurringTransactionsController(IRecurringTransactionService recurringTransactionService)
        {
            _recurringTransactionService = recurringTransactionService ?? throw new ArgumentNullException(nameof(recurringTransactionService));
        }

        /// <summary>
        /// Get all recurring transactions for the current user with filtering and pagination
        /// </summary>
        /// <param name="pageNumber">Page number (1-based, default: 1)</param>
        /// <param name="pageSize">Page size (default: 20)</param>
        /// <param name="isActive">Filter by active status</param>
        /// <param name="pattern">Filter by recurrence pattern</param>
        /// <param name="categoryId">Filter by category ID</param>
        /// <param name="searchTerm">Search term for name or description</param>
        /// <returns>Paginated list of recurring transactions</returns>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<PagedResult<RecurringTransactionDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> GetRecurringTransactions(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? status = null,
            [FromQuery] string? pattern = null,
            [FromQuery] int? categoryId = null,
            [FromQuery] string? searchTerm = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                var filter = new RecurringTransactionFilterDto
                {
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    CategoryId = categoryId,
                    SearchTerm = searchTerm
                };

                // Parse status string to enum if provided
                if (!string.IsNullOrEmpty(status) && Enum.TryParse<RecurringTransactionStatus>(status, true, out var statusEnum))
                {
                    filter.Status = statusEnum;
                }

                // Parse pattern string to enum if provided
                if (!string.IsNullOrEmpty(pattern) && Enum.TryParse<RecurrencePattern>(pattern, true, out var patternEnum))
                {
                    filter.Pattern = patternEnum;
                }

                var result = await _recurringTransactionService.GetUserRecurringTransactionsAsync(userId, filter);
                return SuccessResponse(result, "Recurring transactions retrieved successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve recurring transactions");
            }
        }

        /// <summary>
        /// Get a specific recurring transaction by ID
        /// </summary>
        /// <param name="id">Recurring transaction ID</param>
        /// <returns>Recurring transaction details</returns>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> GetRecurringTransaction(long id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var recurringTransaction = await _recurringTransactionService.GetRecurringTransactionByIdAsync(id, userId);
                
                if (recurringTransaction == null)
                {
                    return NotFoundResponse("Recurring transaction not found");
                }

                return SuccessResponse(recurringTransaction, "Recurring transaction retrieved successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve recurring transaction");
            }
        }

        /// <summary>
        /// Create a new recurring transaction
        /// </summary>
        /// <param name="createDto">Recurring transaction creation data</param>
        /// <returns>Created recurring transaction</returns>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 201)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> CreateRecurringTransaction([FromBody] CreateRecurringTransactionDto createDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return ValidationErrorResponse();
                }

                var userId = GetCurrentUserId();
                var recurringTransaction = await _recurringTransactionService.CreateRecurringTransactionAsync(createDto, userId);
                
                return CreatedAtAction(
                    nameof(GetRecurringTransaction), 
                    new { id = recurringTransaction.Id }, 
                    ApiResponse<RecurringTransactionDto>.IsSuccess(recurringTransaction, "Recurring transaction created successfully"));
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to create recurring transaction");
            }
        }

        /// <summary>
        /// Update an existing recurring transaction
        /// </summary>
        /// <param name="id">Recurring transaction ID</param>
        /// <param name="updateDto">Update data</param>
        /// <returns>Updated recurring transaction</returns>
        [HttpPut("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> UpdateRecurringTransaction(long id, [FromBody] UpdateRecurringTransactionDto updateDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return ValidationErrorResponse();
                }

                var userId = GetCurrentUserId();
                var recurringTransaction = await _recurringTransactionService.UpdateRecurringTransactionAsync(id, updateDto, userId);
                
                if (recurringTransaction == null)
                {
                    return NotFoundResponse("Recurring transaction not found");
                }

                return SuccessResponse(recurringTransaction, "Recurring transaction updated successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to update recurring transaction");
            }
        }

        /// <summary>
        /// Delete a recurring transaction
        /// </summary>
        /// <param name="id">Recurring transaction ID</param>
        /// <returns>Success response</returns>
        [HttpDelete("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<object>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> DeleteRecurringTransaction(long id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var success = await _recurringTransactionService.DeleteRecurringTransactionAsync(id, userId);
                
                if (!success)
                {
                    return NotFoundResponse("Recurring transaction not found");
                }

                return SuccessResponse("Recurring transaction deleted successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to delete recurring transaction");
            }
        }

        /// <summary>
        /// Get recurring transactions that need approval
        /// </summary>
        /// <param name="pageNumber">Page number (1-based, default: 1)</param>
        /// <param name="pageSize">Page size (default: 20)</param>
        /// <returns>Paginated list of recurring transactions needing approval</returns>
        [HttpGet("pending-approval")]
        [ProducesResponseType(typeof(ApiResponse<PagedResult<RecurringTransactionDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> GetRecurringTransactionsNeedingApproval(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = GetCurrentUserId();
                var pendingExecutions = await _recurringTransactionService.GetPendingExecutionsAsync(userId);
                var result = new PagedResult<RecurringTransactionExecutionDto>
                {
                    Items = pendingExecutions.Skip((pageNumber - 1) * pageSize).Take(pageSize),
                    Pagination = new VoxSpend.Core.DTOs.PaginationMetadata
                    {
                        Page = pageNumber,
                        PageSize = pageSize,
                        TotalCount = pendingExecutions.Count(),
                        TotalPages = (int)Math.Ceiling((double)pendingExecutions.Count() / pageSize)
                    }
                };
                return SuccessResponse(result, "Pending recurring transactions retrieved successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve pending recurring transactions");
            }
        }

        /// <summary>
        /// Get execution history for a recurring transaction
        /// </summary>
        /// <param name="id">Recurring transaction ID</param>
        /// <param name="pageNumber">Page number (1-based, default: 1)</param>
        /// <param name="pageSize">Page size (default: 20)</param>
        /// <returns>Paginated execution history</returns>
        [HttpGet("{id:long}/executions")]
        [ProducesResponseType(typeof(ApiResponse<PagedResult<RecurringTransactionExecutionDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> GetRecurringTransactionExecutions(
            long id,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = GetCurrentUserId();
                
                // Verify the recurring transaction belongs to the user
                var recurringTransaction = await _recurringTransactionService.GetRecurringTransactionByIdAsync(id, userId);
                if (recurringTransaction == null)
                {
                    return NotFoundResponse("Recurring transaction not found");
                }

                var result = await _recurringTransactionService.GetExecutionHistoryAsync(id, userId, pageNumber, pageSize);
                return SuccessResponse(result, "Execution history retrieved successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve execution history");
            }
        }

        /// <summary>
        /// Approve a pending execution
        /// </summary>
        /// <param name="executionId">Execution ID</param>
        /// <param name="approvalDto">Approval details</param>
        /// <returns>Success response</returns>
        [HttpPost("executions/{executionId:long}/approve")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionExecutionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> ApproveExecution(long executionId, [FromBody] ApproveExecutionDto approvalDto)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _recurringTransactionService.ApproveExecutionAsync(executionId, approvalDto, userId);
                
                return SuccessResponse(result, "Execution approved successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to approve execution");
            }
        }

        /// <summary>
        /// Pause a recurring transaction
        /// </summary>
        /// <param name="id">Recurring transaction ID</param>
        /// <returns>Success response</returns>
        [HttpPost("{id:long}/pause")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> PauseRecurringTransaction(long id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _recurringTransactionService.PauseRecurringTransactionAsync(id, userId);
                
                return SuccessResponse(result, "Recurring transaction paused successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to pause recurring transaction");
            }
        }

        /// <summary>
        /// Resume a paused recurring transaction
        /// </summary>
        /// <param name="id">Recurring transaction ID</param>
        /// <returns>Success response</returns>
        [HttpPost("{id:long}/resume")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> ResumeRecurringTransaction(long id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _recurringTransactionService.ResumeRecurringTransactionAsync(id, userId);
                
                return SuccessResponse(result, "Recurring transaction resumed successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to resume recurring transaction");
            }
        }

        /// <summary>
        /// TEST ONLY: Manually trigger processing of due recurring transactions (Development environment only)
        /// </summary>
        /// <returns>Success response</returns>
        [HttpPost("test/process-due")]
        [ProducesResponseType(typeof(ApiResponse<object>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        public async Task<IActionResult> TestProcessDueTransactions()
        {
            try
            {
                // Only available in development
                if (!HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
                {
                    return NotFoundResponse("This endpoint is only available in development environment");
                }

                await _recurringTransactionService.ProcessDueRecurringTransactionsAsync();
                await _recurringTransactionService.CalculateNextExecutionDatesAsync();
                
                return SuccessResponse("Processed due recurring transactions and calculated next execution dates");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to process due recurring transactions");
            }
        }

        /// <summary>
        /// TEST ONLY: Get upcoming executions for testing (Development environment only)
        /// </summary>
        /// <param name="daysAhead">Number of days to look ahead</param>
        /// <returns>Upcoming executions</returns>
        [HttpGet("test/upcoming")]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<RecurringTransactionExecutionDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        public async Task<IActionResult> TestGetUpcomingExecutions([FromQuery] int daysAhead = 30)
        {
            try
            {
                if (!HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
                {
                    return NotFoundResponse("This endpoint is only available in development environment");
                }

                var userId = GetCurrentUserId();
                var result = await _recurringTransactionService.GetUpcomingExecutionsAsync(userId, daysAhead);
                
                return SuccessResponse(result, $"Retrieved upcoming executions for next {daysAhead} days");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to get upcoming executions");
            }
        }

        /// <summary>
        /// TEST ONLY: Create a test recurring transaction with immediate execution date (Development environment only)
        /// </summary>
        /// <param name="createDto">Test recurring transaction data</param>
        /// <returns>Created test recurring transaction</returns>
        [HttpPost("test/create-immediate")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 201)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        public async Task<IActionResult> CreateTestRecurringTransaction([FromBody] CreateRecurringTransactionDto createDto)
        {
            try
            {
                // Only available in development
                if (!HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
                {
                    return NotFoundResponse("This endpoint is only available in development environment");
                }

                if (!ModelState.IsValid)
                {
                    return ValidationErrorResponse();
                }

                // Override start date to be in the past for immediate testing
                createDto.StartDate = DateTimeOffset.UtcNow.AddMinutes(-1);
                // Set requires approval to false for easier testing
                createDto.RequiresApproval = false;

                var userId = GetCurrentUserId();
                var recurringTransaction = await _recurringTransactionService.CreateRecurringTransactionAsync(createDto, userId);
                
                return CreatedAtAction(
                    nameof(GetRecurringTransaction), 
                    new { id = recurringTransaction.Id }, 
                    ApiResponse<RecurringTransactionDto>.IsSuccess(recurringTransaction, 
                        "Test recurring transaction created with immediate execution date"));
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to create test recurring transaction");
            }
        }
    }
}