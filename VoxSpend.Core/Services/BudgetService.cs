using VoxSpend.Core.Dtos;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Service for Budget operations
    /// </summary>
    public class BudgetService : IBudgetService
    {
        private readonly IBudgetRepository _budgetRepository;
        public BudgetService(IBudgetRepository budgetRepository)
        {
            _budgetRepository = budgetRepository ?? throw new ArgumentNullException(nameof(budgetRepository));
        }

        public async Task<IEnumerable<BudgetDto>> GetBudgetsAsync(Guid userId, BudgetFilterDto filter)
        {
            var budgets = await _budgetRepository.GetByUserIdAsync(userId);

            // Apply filters
            if (filter.CategoryId.HasValue)
                budgets = budgets.Where(b => b.CategoryId == filter.CategoryId);

            if (!string.IsNullOrEmpty(filter.Period))
                budgets = budgets.Where(b => b.Period == filter.Period);

            if (filter.IsActive.HasValue)
                budgets = budgets.Where(b => b.IsActive == filter.IsActive);

            if (filter.StartDate.HasValue)
                budgets = budgets.Where(b => b.StartDate >= filter.StartDate);

            if (filter.EndDate.HasValue)
                budgets = budgets.Where(b => b.EndDate <= filter.EndDate || b.EndDate == null);

            // Apply sorting
            budgets = filter.SortDescending 
                ? budgets.OrderByDescending(GetSortProperty(filter.SortBy))
                : budgets.OrderBy(GetSortProperty(filter.SortBy));

            // Apply pagination
            var pagedBudgets = budgets
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize);

            return pagedBudgets.Select(b => b.ToDto()).ToList();
        }

        public async Task<BudgetDto?> GetBudgetByIdAsync(int id, Guid userId)
        {
            var budget = await _budgetRepository.GetByIdAsync(id);
            
            if (budget == null || budget.UserId != userId)
                return null;

            return budget.ToDto();
        }

        public async Task<BudgetDto> CreateBudgetAsync(CreateBudgetDto createBudgetDto, Guid userId)
        {
            // Check if budget already exists for this category and period
            var existingBudget = await _budgetRepository.GetBudgetAsync(userId, createBudgetDto.CategoryId, createBudgetDto.Period);
            if (existingBudget != null)
            {
                throw new ValidationException($"A budget already exists for this category and period");
            }

            var budget = createBudgetDto.ToEntity();
            budget.UserId = userId;

            await _budgetRepository.AddAsync(budget);
            return budget.ToDto();
        }

        public async Task<BudgetDto> UpdateBudgetAsync(int id, UpdateBudgetDto updateBudgetDto, Guid userId)
        {
            var budget = await _budgetRepository.GetByIdAsync(id);
            
            if (budget == null || budget.UserId != userId)
                throw new EntityNotFoundException(typeof(Budget), id);

            updateBudgetDto.ApplyTo(budget);
            await _budgetRepository.UpdateAsync(budget);

            return budget.ToDto();
        }

        public async Task DeleteBudgetAsync(int id, Guid userId)
        {
            var budget = await _budgetRepository.GetByIdAsync(id);
            
            if (budget == null || budget.UserId != userId)
                throw new EntityNotFoundException(typeof(Budget), id);

            await _budgetRepository.DeleteAsync(budget);
        }

        public async Task<BudgetDto> GetBudgetWithSpendingAsync(int id, Guid userId)
        {
            var budget = await _budgetRepository.GetByIdAsync(id);
            
            if (budget == null || budget.UserId != userId)
                throw new EntityNotFoundException(typeof(Budget), id);

            var budgetDto = budget.ToDto();

            // Calculate spending
            var endDate = budget.EndDate ?? DateTime.UtcNow.Date;
            budgetDto.SpentAmount = await _budgetRepository.GetSpentAmountAsync(id, budget.StartDate, endDate);
            budgetDto.RemainingAmount = Math.Max(0, budget.Amount - budgetDto.SpentAmount);
            budgetDto.SpentPercentage = budget.Amount > 0 ? (budgetDto.SpentAmount / budget.Amount) * 100 : 0;

            return budgetDto;
        }

        public async Task<IEnumerable<BudgetDto>> GetActiveBudgetsWithSpendingAsync(Guid userId)
        {
            var budgets = await _budgetRepository.GetActiveBudgetsAsync(userId);
            var budgetDtos = budgets.Select(b => b.ToDto()).ToList();

            // Calculate spending for each budget
            foreach (var budgetDto in budgetDtos)
            {
                var budget = budgets.First(b => b.Id == budgetDto.Id);
                var endDate = budget.EndDate ?? DateTime.UtcNow.Date;
                budgetDto.SpentAmount = await _budgetRepository.GetSpentAmountAsync(budgetDto.Id, budget.StartDate, endDate);
                budgetDto.RemainingAmount = Math.Max(0, budget.Amount - budgetDto.SpentAmount);
                budgetDto.SpentPercentage = budget.Amount > 0 ? (budgetDto.SpentAmount / budget.Amount) * 100 : 0;
            }

            return budgetDtos;
        }

        private static Func<Budget, object> GetSortProperty(string sortBy) => sortBy?.ToLower() switch
        {
            "amount" => b => b.Amount,
            "period" => b => b.Period,
            "isactive" => b => b.IsActive,
            "enddate" => b => b.EndDate ?? DateTime.MaxValue,
            "createdat" => b => b.CreatedAt,
            _ => b => b.StartDate
        };
    }
}