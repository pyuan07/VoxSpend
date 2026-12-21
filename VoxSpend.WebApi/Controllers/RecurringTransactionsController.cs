using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Enums;
using VoxSpend.WebApi.Filters;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Recurring transactions (subscriptions, rent, salary…) of the current user.
    /// Every action is scoped to the signed-in user; other users' rules are reported as not found.
    /// </summary>
    [Route("api/recurring-transactions")]
    [Produces("application/json")]
    [RecurringTransactionsFeature]
    public class RecurringTransactionsController : BaseController
    {
        private readonly IRecurringTransactionService _recurringTransactionService;

        public RecurringTransactionsController(IRecurringTransactionService recurringTransactionService)
        {
            _recurringTransactionService = recurringTransactionService ?? throw new ArgumentNullException(nameof(recurringTransactionService));
        }

        /// <summary>
        /// Get the current user's recurring transactions, optionally filtered by status
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<PagedResult<RecurringTransactionDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> GetRecurringTransactions(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? status = null)
        {
            var userId = GetCurrentUserId();
            var filter = new RecurringTransactionFilterDto { PageNumber = pageNumber, PageSize = pageSize };
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<RecurringTransactionStatus>(status, true, out var statusEnum))
            {
                filter.Status = statusEnum;
            }

            var result = await _recurringTransactionService.GetUserRecurringTransactionsAsync(userId, filter);
            return SuccessResponse(result, "Recurring transactions retrieved successfully");
        }

        /// <summary>
        /// Get a specific recurring transaction by ID
        /// </summary>
        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> GetRecurringTransaction(long id)
        {
            var userId = GetCurrentUserId();
            var recurringTransaction = await _recurringTransactionService.GetRecurringTransactionByIdAsync(id, userId);
            if (recurringTransaction == null)
            {
                return NotFoundResponse("Recurring transaction not found");
            }

            return SuccessResponse(recurringTransaction, "Recurring transaction retrieved successfully");
        }

        /// <summary>
        /// Create a new recurring transaction
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 201)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> CreateRecurringTransaction([FromBody] CreateRecurringTransactionDto createDto)
        {
            var userId = GetCurrentUserId();
            var recurringTransaction = await _recurringTransactionService.CreateRecurringTransactionAsync(createDto, userId);

            return CreatedAtAction(
                nameof(GetRecurringTransaction),
                new { id = recurringTransaction.Id },
                ApiResponse<RecurringTransactionDto>.IsSuccess(recurringTransaction, "Recurring transaction created successfully"));
        }

        /// <summary>
        /// Update an existing recurring transaction
        /// </summary>
        [HttpPut("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> UpdateRecurringTransaction(long id, [FromBody] UpdateRecurringTransactionDto updateDto)
        {
            var userId = GetCurrentUserId();
            var recurringTransaction = await _recurringTransactionService.UpdateRecurringTransactionAsync(id, updateDto, userId);
            return SuccessResponse(recurringTransaction, "Recurring transaction updated successfully");
        }

        /// <summary>
        /// Delete a recurring transaction. Transactions it already created are kept.
        /// </summary>
        [HttpDelete("{id:long}")]
        [ProducesResponseType(typeof(ApiResponse<object>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> DeleteRecurringTransaction(long id)
        {
            var userId = GetCurrentUserId();
            var success = await _recurringTransactionService.DeleteRecurringTransactionAsync(id, userId);
            if (!success)
            {
                return NotFoundResponse("Recurring transaction not found");
            }

            return SuccessResponse("Recurring transaction deleted successfully");
        }

        /// <summary>
        /// Get occurrences waiting for the current user's approval
        /// </summary>
        [HttpGet("pending-approval")]
        [ProducesResponseType(typeof(ApiResponse<PagedResult<RecurringTransactionExecutionDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> GetPendingApprovals(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            var userId = GetCurrentUserId();
            var page = Math.Max(1, pageNumber);
            var size = Math.Clamp(pageSize, 1, 100);
            var pending = (await _recurringTransactionService.GetPendingExecutionsAsync(userId)).ToList();

            var result = new PagedResult<RecurringTransactionExecutionDto>
            {
                Items = pending.Skip((page - 1) * size).Take(size).ToList(),
                Pagination = new PaginationMetadata
                {
                    Page = page,
                    PageSize = size,
                    TotalCount = pending.Count,
                    TotalPages = (int)Math.Ceiling(pending.Count / (double)size)
                }
            };
            return SuccessResponse(result, "Pending recurring transactions retrieved successfully");
        }

        /// <summary>
        /// Get execution history for a recurring transaction
        /// </summary>
        [HttpGet("{id:long}/executions")]
        [ProducesResponseType(typeof(ApiResponse<PagedResult<RecurringTransactionExecutionDto>>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> GetRecurringTransactionExecutions(
            long id,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            var userId = GetCurrentUserId();
            var result = await _recurringTransactionService.GetExecutionHistoryAsync(id, userId, pageNumber, pageSize);
            return SuccessResponse(result, "Execution history retrieved successfully");
        }

        /// <summary>
        /// Approve a pending occurrence: its transaction is recorded immediately
        /// </summary>
        [HttpPost("executions/{executionId:long}/approve")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionExecutionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> ApproveExecution(long executionId, [FromBody] ApproveExecutionDto approvalDto)
        {
            var userId = GetCurrentUserId();
            var result = await _recurringTransactionService.ApproveExecutionAsync(executionId, approvalDto, userId);
            return SuccessResponse(result, "Execution approved successfully");
        }

        /// <summary>
        /// Skip a pending occurrence, optionally pausing the recurring transaction
        /// </summary>
        [HttpPost("executions/{executionId:long}/reject")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionExecutionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> RejectExecution(long executionId, [FromBody] RejectExecutionDto rejectionDto)
        {
            var userId = GetCurrentUserId();
            var result = await _recurringTransactionService.RejectExecutionAsync(executionId, rejectionDto, userId);
            return SuccessResponse(result, "Execution skipped successfully");
        }

        /// <summary>
        /// Pause a recurring transaction
        /// </summary>
        [HttpPost("{id:long}/pause")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> PauseRecurringTransaction(long id)
        {
            var userId = GetCurrentUserId();
            var result = await _recurringTransactionService.PauseRecurringTransactionAsync(id, userId);
            return SuccessResponse(result, "Recurring transaction paused successfully");
        }

        /// <summary>
        /// Resume a paused recurring transaction; occurrences missed while paused are skipped
        /// </summary>
        [HttpPost("{id:long}/resume")]
        [ProducesResponseType(typeof(ApiResponse<RecurringTransactionDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<object>), 400)]
        [ProducesResponseType(typeof(ApiResponse<object>), 404)]
        [ProducesResponseType(typeof(ApiResponse<object>), 401)]
        public async Task<IActionResult> ResumeRecurringTransaction(long id)
        {
            var userId = GetCurrentUserId();
            var result = await _recurringTransactionService.ResumeRecurringTransactionAsync(id, userId);
            return SuccessResponse(result, "Recurring transaction resumed successfully");
        }
    }
}
