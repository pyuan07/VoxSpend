using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Monthly per-category budgets and the spending against them
    /// </summary>
    public class BudgetService : IBudgetService
    {
        /// <summary>Budgets managed by this service are always monthly.</summary>
        public const string MonthlyPeriod = "Monthly";

        private readonly IBudgetRepository _budgetRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly ITransactionRepository _transactionRepository;
        private readonly IUserService _userService;
        private readonly ICurrencyRateService _currencyRateService;

        public BudgetService(
            IBudgetRepository budgetRepository,
            ICategoryRepository categoryRepository,
            ITransactionRepository transactionRepository,
            IUserService userService,
            ICurrencyRateService currencyRateService)
        {
            _budgetRepository = budgetRepository ?? throw new ArgumentNullException(nameof(budgetRepository));
            _categoryRepository = categoryRepository ?? throw new ArgumentNullException(nameof(categoryRepository));
            _transactionRepository = transactionRepository ?? throw new ArgumentNullException(nameof(transactionRepository));
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _currencyRateService = currencyRateService ?? throw new ArgumentNullException(nameof(currencyRateService));
        }

        public async Task<IReadOnlyList<BudgetDto>> GetBudgetsAsync(Guid userId)
        {
            var budgets = await GetMonthlyBudgetsAsync(userId);
            return budgets.Select(b => b.ToDto()).ToList();
        }

        public async Task<BudgetDto?> GetBudgetByIdAsync(int id, Guid userId)
        {
            var budget = await _budgetRepository.GetUserBudgetAsync(id, userId);
            return budget == null ? null : budget.ToDto();
        }

        public async Task<BudgetDto> CreateBudgetAsync(SaveBudgetDto dto, Guid userId)
        {
            ArgumentNullException.ThrowIfNull(dto);
            var category = await GetUsableCategoryAsync(dto.CategoryId, userId);
            await EnsureNoOtherBudgetAsync(userId, category.Id, exceptBudgetId: null);

            var now = DateTimeOffset.UtcNow;
            var budget = new Budget
            {
                UserId = userId,
                CategoryId = category.Id,
                Amount = dto.Amount,
                Period = MonthlyPeriod,
                StartDate = now.UtcDateTime.Date,
                IsActive = true,
                Notes = NormalizeNotes(dto.Notes),
                CreatedAt = now,
                UpdatedAt = now
            };

            await _budgetRepository.AddAsync(budget);
            budget.Category = category;
            return budget.ToDto();
        }

        public async Task<BudgetDto> UpdateBudgetAsync(int id, SaveBudgetDto dto, Guid userId)
        {
            ArgumentNullException.ThrowIfNull(dto);
            var budget = await _budgetRepository.GetUserBudgetAsync(id, userId)
                ?? throw new EntityNotFoundException("Budget not found");

            var category = await GetUsableCategoryAsync(dto.CategoryId, userId);
            if (category.Id != budget.CategoryId)
                await EnsureNoOtherBudgetAsync(userId, category.Id, exceptBudgetId: budget.Id);

            budget.CategoryId = category.Id;
            budget.Category = category;
            budget.Amount = dto.Amount;
            budget.Notes = NormalizeNotes(dto.Notes);
            budget.UpdatedAt = DateTimeOffset.UtcNow;

            await _budgetRepository.UpdateAsync(budget);
            return budget.ToDto();
        }

        public async Task DeleteBudgetAsync(int id, Guid userId)
        {
            var budget = await _budgetRepository.GetUserBudgetAsync(id, userId)
                ?? throw new EntityNotFoundException("Budget not found");

            await _budgetRepository.DeleteAsync(budget);
        }

        public async Task<BudgetStatusDto> GetStatusAsync(Guid userId, int year, int month, string? timeZoneId)
        {
            if (year < 2000 || year > 2100)
                throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 2000 and 2100.");
            if (month < 1 || month > 12)
                throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");

            var user = await _userService.GetUserByIdAsync(userId)
                ?? throw new ArgumentException($"User with ID {userId} not found");
            var targetCurrency = user.DefaultCurrency.ToString();
            var timeZone = UserTimeZone.FindOrUtc(timeZoneId);

            // The month runs from local midnight on the 1st to local midnight on the 1st of the next
            // month in the user's time zone, expressed in UTC (Npgsql only accepts UTC offsets for
            // timestamptz parameters). The end is exclusive.
            var monthStart = new DateOnly(year, month, 1);
            var from = UserTimeZone.StartOfDayUtc(monthStart, timeZone);
            var to = UserTimeZone.StartOfDayUtc(monthStart.AddMonths(1), timeZone);

            var budgets = await GetMonthlyBudgetsAsync(userId);
            var categoryIds = budgets.Select(b => b.CategoryId!.Value).Distinct().ToList();

            var rows = await _transactionRepository.GetQueryable()
                .Where(t => t.UserId == userId
                            && t.Type == TransactionType.Expense
                            && t.TransactionDate >= from
                            && t.TransactionDate < to
                            && categoryIds.Contains(t.CategoryId))
                .Select(t => new { t.CategoryId, t.Amount, t.Currency })
                .ToListAsync();

            // Sum per (category, currency) first so each currency is converted once per category, not once per row.
            var spentByCategory = new Dictionary<int, decimal>();
            foreach (var group in rows.GroupBy(r => (r.CategoryId, r.Currency)))
            {
                var amount = await ConvertAmountAsync(group.Sum(r => r.Amount), group.Key.Currency, targetCurrency);
                spentByCategory[group.Key.CategoryId] = spentByCategory.GetValueOrDefault(group.Key.CategoryId) + amount;
            }

            var items = budgets
                .Select(b => BuildStatusItem(b, spentByCategory.GetValueOrDefault(b.CategoryId!.Value)))
                .ToList();

            return new BudgetStatusDto
            {
                Year = year,
                Month = month,
                TimeZone = timeZone.Id,
                Currency = targetCurrency,
                WarningCount = items.Count(i => i.State == BudgetStates.Warning),
                ExceededCount = items.Count(i => i.State == BudgetStates.Exceeded),
                Items = items
            };
        }

        /// <summary>
        /// State for spending <paramref name="spent"/> against <paramref name="limit"/>:
        /// exceeded from 100%, warning from 80%, ok below.
        /// </summary>
        public static string GetState(decimal spent, decimal limit)
        {
            if (limit <= 0)
                return spent > 0 ? BudgetStates.Exceeded : BudgetStates.Ok;
            if (spent >= limit * BudgetStates.ExceededPercent / 100m)
                return BudgetStates.Exceeded;
            if (spent >= limit * BudgetStates.WarningPercent / 100m)
                return BudgetStates.Warning;
            return BudgetStates.Ok;
        }

        private static BudgetStatusItemDto BuildStatusItem(Budget budget, decimal spent) => new()
        {
            BudgetId = budget.Id,
            CategoryId = budget.CategoryId!.Value,
            CategoryName = budget.Category?.Name,
            CategoryIcon = budget.Category?.Icon,
            CategoryColor = budget.Category?.Color,
            Limit = budget.Amount,
            Spent = spent,
            Remaining = budget.Amount - spent,
            Percent = budget.Amount > 0 ? Math.Round(spent / budget.Amount * 100m, 1) : 0m,
            State = GetState(spent, budget.Amount)
        };

        private async Task<List<Budget>> GetMonthlyBudgetsAsync(Guid userId)
        {
            var budgets = await _budgetRepository.GetActiveBudgetsAsync(userId);
            return budgets
                .Where(b => b.CategoryId.HasValue && b.Period == MonthlyPeriod)
                .OrderBy(b => b.Category?.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(b => b.Id)
                .ToList();
        }

        /// <summary>
        /// The category, if it exists, is an expense category and is shared or owned by the user.
        /// </summary>
        private async Task<Category> GetUsableCategoryAsync(int? categoryId, Guid userId)
        {
            if (categoryId is not int id)
                throw new ValidationException("A category is required");

            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null || (category.UserId.HasValue && category.UserId != userId))
                throw new ValidationException($"Category with ID {id} does not exist");
            if (category.Type != TransactionType.Expense)
                throw new ValidationException("Budgets can only be set for expense categories");

            return category;
        }

        private async Task EnsureNoOtherBudgetAsync(Guid userId, int categoryId, int? exceptBudgetId)
        {
            var existing = await _budgetRepository.GetBudgetAsync(userId, categoryId, MonthlyPeriod);
            if (existing != null && existing.Id != exceptBudgetId)
                throw new ValidationException("This category already has a budget");
        }

        private static string? NormalizeNotes(string? notes)
            => string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        private async Task<decimal> ConvertAmountAsync(decimal amount, CurrencyCode currency, string targetCurrency)
        {
            if (currency.ToString() == targetCurrency)
                return amount;
            return await _currencyRateService.ConvertCurrencyAsync(amount, currency.ToString(), targetCurrency);
        }
    }
}
