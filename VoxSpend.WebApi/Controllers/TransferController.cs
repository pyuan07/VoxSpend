using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Controller for handling account transfers with currency conversion
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TransferController : ControllerBase
    {
        private readonly ITransferService _transferService;
        private readonly ILogger<TransferController> _logger;

        public TransferController(
            ITransferService transferService,
            ILogger<TransferController> logger)
        {
            _transferService = transferService;
            _logger = logger;
        }

        // REMOVED: Preview endpoint - now using separate currency API and local calculations

        /// <summary>
        /// Execute a transfer operation
        /// Frontend should get exchange rate from Currency API first
        /// </summary>
        [HttpPost("execute")]
        public async Task<ActionResult<ApiResponse<TransferResult>>> ExecuteTransfer([FromBody] TransferRequestDto request)
        {
            try
            {
                var userId = GetCurrentUserId();

                // Validate request
                if (!request.Amount.HasValue || request.Amount <= 0)
                {
                    return BadRequest(new ApiResponse<TransferResult>
                    {
                        Success = false,
                        Message = "Transfer amount must be greater than zero"
                    });
                }

                if (request.FromAccountId == request.ToAccountId)
                {
                    return BadRequest(new ApiResponse<TransferResult>
                    {
                        Success = false,
                        Message = "Cannot transfer to the same account"
                    });
                }

                // Convert DTO to internal request
                var internalRequest = new Core.Interfaces.TransferRequest
                {
                    UserId = userId,
                    FromAccountId = request.FromAccountId,
                    ToAccountId = request.ToAccountId,
                    Amount = request.Amount,
                    CustomExchangeRate = request.CustomExchangeRate,
                    Description = request.Description,
                    TransferType = request.TransferType ?? "MoneyTransfer",
                    TransferBalance = request.TransferBalance ?? false,
                    TransferTransactions = request.TransferTransactions ?? false,
                    TransferDate = !string.IsNullOrEmpty(request.TransferDate) ? DateTimeOffset.Parse(request.TransferDate) : null
                };

                var result = await _transferService.TransferTransactionsAsync(internalRequest);
                
                if (result.Success)
                {
                    return Ok(new ApiResponse<TransferResult>
                    {
                        Success = true,
                        Data = result,
                        Message = result.Message
                    });
                }
                else
                {
                    return BadRequest(new ApiResponse<TransferResult>
                    {
                        Success = false,
                        Data = result,
                        Message = result.Message
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing transfer");
                return BadRequest(new ApiResponse<TransferResult>
                {
                    Success = false,
                    Message = "Failed to execute transfer"
                });
            }
        }

        // REMOVED: GetAvailableAccounts endpoint - use existing AccountsController instead

        /// <summary>
        /// Get transfer history for the current user
        /// </summary>
        [HttpGet("history")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<TransferSummary>>>> GetTransferHistory()
        {
            try
            {
                var userId = GetCurrentUserId();
                var history = await _transferService.GetTransferHistoryAsync(userId);
                
                return Ok(new ApiResponse<IReadOnlyList<TransferSummary>>
                {
                    Success = true,
                    Data = history,
                    Message = $"Retrieved {history.Count} transfer records"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting transfer history");
                return BadRequest(new ApiResponse<IReadOnlyList<TransferSummary>>
                {
                    Success = false,
                    Message = "Failed to get transfer history"
                });
            }
        }

        // MOVED: Exchange rate endpoints moved to CurrencyController for better separation

        // MOVED: Update rates endpoint moved to CurrencyController

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedAccessException("Invalid or missing user ID");
            }
            return userId;
        }
    }

    // MOVED: ExchangeRateResponse moved to CurrencyController
}