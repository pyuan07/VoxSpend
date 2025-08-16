using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.DTOs;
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
        /// Execute a transfer operation using the new simplified flow
        /// Frontend should get exchange rate from Currency API first
        /// </summary>
        [HttpPost("execute")]
        public async Task<ActionResult<ApiResponse<SimpleTransferResult>>> ExecuteTransfer([FromBody] SimpleTransferRequest request)
        {
            try
            {
                var userId = GetCurrentUserId();

                // Validate request
                if (request.Amount <= 0)
                {
                    return BadRequest(new ApiResponse<SimpleTransferResult>
                    {
                        Success = false,
                        Message = "Transfer amount must be greater than zero"
                    });
                }

                if (request.FromAccountId == request.ToAccountId)
                {
                    return BadRequest(new ApiResponse<SimpleTransferResult>
                    {
                        Success = false,
                        Message = "Cannot transfer to the same account"
                    });
                }

                // Convert to internal transfer request
                var internalRequest = new TransferRequest
                {
                    UserId = userId,
                    FromAccountId = request.FromAccountId,
                    ToAccountId = request.ToAccountId,
                    Amount = request.Amount,
                    CustomExchangeRate = request.ExchangeRate,
                    Description = request.Description,
                    TransferType = "MoneyTransfer"
                };

                var result = await _transferService.TransferTransactionsAsync(internalRequest);
                
                if (result.Success)
                {
                    // Get account info for currencies
                    var fromAccount = await _transferService.GetAccountAsync(request.FromAccountId, userId);
                    var toAccount = await _transferService.GetAccountAsync(request.ToAccountId, userId);

                    // Convert to simplified response
                    var simpleResult = new SimpleTransferResult
                    {
                        Success = true,
                        Message = result.Message,
                        TransferRecordId = result.TransferRecordId,
                        AmountTransferred = result.BalanceTransferred,
                        ConvertedAmount = result.ConvertedBalance,
                        FromCurrency = fromAccount?.Currency.ToString() ?? "",
                        ToCurrency = toAccount?.Currency.ToString() ?? "",
                        ExchangeRateUsed = result.ExchangeRateUsed
                    };

                    return Ok(new ApiResponse<SimpleTransferResult>
                    {
                        Success = true,
                        Data = simpleResult,
                        Message = result.Message
                    });
                }
                else
                {
                    return BadRequest(new ApiResponse<SimpleTransferResult>
                    {
                        Success = false,
                        Data = new SimpleTransferResult
                        {
                            Success = false,
                            Message = result.Message
                        },
                        Message = result.Message
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing transfer");
                return BadRequest(new ApiResponse<SimpleTransferResult>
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
        public async Task<ActionResult<ApiResponse<IReadOnlyList<TransferRecord>>>> GetTransferHistory(
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 50)
        {
            try
            {
                var userId = GetCurrentUserId();
                var history = await _transferService.GetTransferHistoryAsync(userId, page, pageSize);
                
                return Ok(new ApiResponse<IReadOnlyList<TransferRecord>>
                {
                    Success = true,
                    Data = history,
                    Message = $"Retrieved {history.Count} transfer records"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting transfer history");
                return BadRequest(new ApiResponse<IReadOnlyList<TransferRecord>>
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