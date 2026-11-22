using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Monthly per-category budgets of the current user
    /// </summary>
    public class BudgetsController : BaseController
    {
        private readonly IBudgetService _budgetService;
        private readonly ILogger<BudgetsController> _logger;

        public BudgetsController(IBudgetService budgetService, ILogger<BudgetsController> logger)
        {
            _budgetService = budgetService;
            _logger = logger;
        }

        /// <summary>
        /// Lists the current user's budgets
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetBudgets()
        {
            try
            {
                var budgets = await _budgetService.GetBudgetsAsync(GetCurrentUserId());
                return SuccessResponse(budgets);
            }
            catch (Exception ex)
            {
                return HandleBudgetException(ex, "Error retrieving budgets");
            }
        }

        /// <summary>
        /// Spending against each budget for a calendar month (defaults to the current month)
        /// in <paramref name="timeZone"/> (IANA or Windows id; UTC if missing or unknown).
        /// </summary>
        [HttpGet("status")]
        public async Task<IActionResult> GetStatus(
            [FromQuery] int? year = null,
            [FromQuery] int? month = null,
            [FromQuery] string? timeZone = null)
        {
            try
            {
                var today = DateTime.UtcNow;
                var status = await _budgetService.GetStatusAsync(
                    GetCurrentUserId(), year ?? today.Year, month ?? today.Month, timeZone);
                return SuccessResponse(status);
            }
            catch (Exception ex)
            {
                return HandleBudgetException(ex, "Error retrieving budget status");
            }
        }

        /// <summary>
        /// Gets one of the current user's budgets
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetBudget(int id)
        {
            try
            {
                var budget = await _budgetService.GetBudgetByIdAsync(id, GetCurrentUserId());
                return budget == null ? NotFoundResponse("Budget not found") : SuccessResponse(budget);
            }
            catch (Exception ex)
            {
                return HandleBudgetException(ex, "Error retrieving budget");
            }
        }

        /// <summary>
        /// Creates a monthly budget for an expense category
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateBudget([FromBody] SaveBudgetDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationErrorResponse();

            try
            {
                var budget = await _budgetService.CreateBudgetAsync(dto, GetCurrentUserId());
                return SuccessResponse(budget, "Budget created");
            }
            catch (Exception ex)
            {
                return HandleBudgetException(ex, "Error creating budget");
            }
        }

        /// <summary>
        /// Updates one of the current user's budgets
        /// </summary>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateBudget(int id, [FromBody] SaveBudgetDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationErrorResponse();

            try
            {
                var budget = await _budgetService.UpdateBudgetAsync(id, dto, GetCurrentUserId());
                return SuccessResponse(budget, "Budget updated");
            }
            catch (Exception ex)
            {
                return HandleBudgetException(ex, "Error updating budget");
            }
        }

        /// <summary>
        /// Deletes one of the current user's budgets
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteBudget(int id)
        {
            try
            {
                await _budgetService.DeleteBudgetAsync(id, GetCurrentUserId());
                return SuccessResponse("Budget deleted");
            }
            catch (Exception ex)
            {
                return HandleBudgetException(ex, "Error deleting budget");
            }
        }

        private IActionResult HandleBudgetException(Exception ex, string message)
        {
            switch (ex)
            {
                case EntityNotFoundException:
                    return NotFoundResponse("Budget not found");
                case ValidationException validation:
                    return ErrorResponse(validation.Message, validation.ValidationErrors);
                default:
                    _logger.LogError(ex, "{Message}", message);
                    return HandleException(ex, message);
            }
        }
    }
}
