using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Monthly per-category budgets of the current user
    /// </summary>
    public class BudgetsController : BaseController
    {
        private readonly IBudgetService _budgetService;

        public BudgetsController(IBudgetService budgetService)
        {
            _budgetService = budgetService;
        }

        /// <summary>
        /// Lists the current user's budgets
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetBudgets()
        {
            var budgets = await _budgetService.GetBudgetsAsync(GetCurrentUserId());
            return SuccessResponse(budgets);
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
            var today = DateTime.UtcNow;
            var status = await _budgetService.GetStatusAsync(
                GetCurrentUserId(), year ?? today.Year, month ?? today.Month, timeZone);
            return SuccessResponse(status);
        }

        /// <summary>
        /// Gets one of the current user's budgets
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetBudget(int id)
        {
            var budget = await _budgetService.GetBudgetByIdAsync(id, GetCurrentUserId());
            return budget == null ? NotFoundResponse("Budget not found") : SuccessResponse(budget);
        }

        /// <summary>
        /// Creates a monthly budget for an expense category
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateBudget([FromBody] SaveBudgetDto dto)
        {
            var budget = await _budgetService.CreateBudgetAsync(dto, GetCurrentUserId());
            return SuccessResponse(budget, "Budget created");
        }

        /// <summary>
        /// Updates one of the current user's budgets
        /// </summary>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateBudget(int id, [FromBody] SaveBudgetDto dto)
        {
            var budget = await _budgetService.UpdateBudgetAsync(id, dto, GetCurrentUserId());
            return SuccessResponse(budget, "Budget updated");
        }

        /// <summary>
        /// Deletes one of the current user's budgets
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteBudget(int id)
        {
            await _budgetService.DeleteBudgetAsync(id, GetCurrentUserId());
            return SuccessResponse("Budget deleted");
        }
    }
}
