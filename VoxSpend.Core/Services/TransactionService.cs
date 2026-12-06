using System.Text;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Core.Models;
using VoxSpend.Core.Services.Currency;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Filters;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services;

public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly ICategoryService _categoryService;
    private readonly ITagService _tagService;
    private readonly IAccountBalanceService _balanceService;
    private readonly ITransactionCurrencyConverter? _currencyConverter;

    public TransactionService(
        ITransactionRepository transactionRepository,
        ICategoryService categoryService,
        ITagService tagService,
        IAccountBalanceService balanceService,
        ITransactionCurrencyConverter? currencyConverter = null)
    {
        _currencyConverter = currencyConverter;
        _transactionRepository = transactionRepository ?? throw new ArgumentNullException(nameof(transactionRepository));
        _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        _tagService = tagService ?? throw new ArgumentNullException(nameof(tagService));
        _balanceService = balanceService ?? throw new ArgumentNullException(nameof(balanceService));
    }

    public async Task<PagedResult<TransactionDto>> GetTransactionsAsync(TransactionFilterSpecification filter)
    {
        var query = _transactionRepository.GetQueryable();
        query = filter.ApplyTo(query);
        query = query.Include(e => e.Category)
                     .Include(e => e.TransactionTags)
                     .ThenInclude(tt => tt.Tag);

        var totalCount = await query.CountAsync();
        var skip = (filter.Page - 1) * filter.PageSize;
        var pagedTransactions = await query.Skip(skip).Take(filter.PageSize).ToListAsync();
        var totalPages = totalCount > 0 ? (int)Math.Ceiling(totalCount / (double)filter.PageSize) : 0;

        var transactionDtos = pagedTransactions
            .Select(e => e.ToDto())
            .ToList();

        return new PagedResult<TransactionDto>
        {
            Items = transactionDtos,
            Pagination = new PaginationMetadata
            {
                TotalCount = totalCount,
                Page = filter.Page,
                PageSize = filter.PageSize,
                TotalPages = totalPages
            }
        };
    }

    /// <summary>How many categories the totals list (the transaction list's side panel).</summary>
    public const int TopCategoryLimit = 8;

    public async Task<TransactionTotalsDto> GetTotalsAsync(TransactionFilterSpecification filter)
    {
        var query = filter.ApplyFilters(_transactionRepository.GetQueryable());

        var count = await query.CountAsync();
        var sums = await query
            .Where(e => e.Type == TransactionType.Income || e.Type == TransactionType.Expense)
            .GroupBy(e => new { e.Currency, e.Type })
            .Select(g => new { g.Key.Currency, g.Key.Type, Total = g.Sum(e => e.Amount) })
            .ToListAsync();

        var byCurrency = sums
            .GroupBy(s => s.Currency)
            .OrderBy(g => g.Key.ToString(), StringComparer.Ordinal)
            .Select(g => new CurrencyTotalDto
            {
                Currency = g.Key.ToString(),
                Income = g.Where(s => s.Type == TransactionType.Income).Sum(s => Math.Abs(s.Total)),
                Expense = g.Where(s => s.Type == TransactionType.Expense).Sum(s => Math.Abs(s.Total)),
            })
            .ToList();

        var categories = await query
            .Where(e => e.Type == TransactionType.Income || e.Type == TransactionType.Expense)
            .GroupBy(e => new { e.CategoryId, e.Category.Name, e.Category.Color, e.Currency, e.Type })
            .Select(g => new
            {
                g.Key.CategoryId,
                g.Key.Name,
                g.Key.Color,
                g.Key.Currency,
                g.Key.Type,
                Total = g.Sum(e => e.Amount),
                Count = g.Count()
            })
            .ToListAsync();

        var topCategories = categories
            .Select(c => new CategoryTotalDto
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Color = c.Color,
                Currency = c.Currency.ToString(),
                Type = c.Type.ToString(),
                Total = Math.Abs(c.Total),
                Count = c.Count
            })
            .OrderBy(c => c.Type == nameof(TransactionType.Expense) ? 0 : 1)
            .ThenByDescending(c => c.Total)
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .Take(TopCategoryLimit)
            .ToList();

        return new TransactionTotalsDto { Count = count, ByCurrency = byCurrency, TopCategories = topCategories };
    }

    public async Task<Transaction> GetTransactionByIdAsync(long id, Guid userId)
    {
        var transaction = await _transactionRepository.FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new EntityNotFoundException(typeof(Transaction), id);

        if (transaction.UserId != userId)
            throw new UnauthorizedException("You are not authorized to access this Transaction");

        return transaction;
    }

    public async Task<Transaction> CreateTransactionAsync(CreateTransactionDto createTransactionDto, Guid userId)
    {
        // Validate everything the transaction references before writing anything
        var category = await _categoryService.GetCategoryByIdAsync(createTransactionDto.CategoryId, userId)
            ?? throw new ValidationException($"Category with ID {createTransactionDto.CategoryId} does not exist");

        await EnsureTagsAccessibleAsync(createTransactionDto.TagIds, userId);

        if (createTransactionDto.AccountId > 0)
        {
            await _balanceService.EnsureAccountAccessibleAsync(createTransactionDto.AccountId, userId);
            await FillAccountSideAsync(createTransactionDto, userId);
        }

        var transactionEntity = createTransactionDto.ToEntity();
        transactionEntity.UserId = userId;
        transactionEntity.CategoryId = category.Id;
        transactionEntity.Category = null!;

        return await _transactionRepository.ExecuteInTransactionAsync(async () =>
        {
            var createdTransaction = await _transactionRepository.AddAsync(transactionEntity);

            if (createTransactionDto.TagIds?.Any() == true)
                await _tagService.AssociateTagsWithTransactionAsync(createdTransaction.Id, createTransactionDto.TagIds);

            if (createTransactionDto.AccountId > 0)
            {
                await _balanceService.ApplyTransactionAsync(createTransactionDto.AccountId, MoneyAmounts.Of(createdTransaction), createdTransaction.Type, userId);
            }

            return createdTransaction;
        });
    }

    public async Task<IEnumerable<Transaction>> CreateTransactionByBatchAsync(
        IEnumerable<CreateTransactionDto> createTransactionDtos, Guid userId)
    {
        if (createTransactionDtos == null || !createTransactionDtos.Any())
            throw new ValidationException("No transactions provided for batch creation");

        var dtoList = createTransactionDtos.ToList();
        var accessibleCategoryIds = (await _categoryService.GetCategoriesAsync(userId)).Select(c => c.Id).ToHashSet();
        var entities = BuildBatchEntities(dtoList, accessibleCategoryIds, userId);

        var allTagIds = dtoList.Where(d => d.TagIds != null).SelectMany(d => d.TagIds).Distinct().ToList();
        await EnsureTagsAccessibleAsync(allTagIds, userId);

        foreach (var accountId in dtoList.Where(d => d.AccountId > 0).Select(d => d.AccountId).Distinct())
            await _balanceService.EnsureAccountAccessibleAsync(accountId, userId);

        // Convert before building the rows, so each balance moves in its own account's currency
        foreach (var dto in dtoList.Where(d => d.AccountId > 0))
            await FillAccountSideAsync(dto, userId);
        for (int i = 0; i < dtoList.Count; i++)
        {
            entities[i].OriginalAmount = dtoList[i].OriginalAmount;
            entities[i].OriginalCurrency = dtoList[i].OriginalCurrency;
            entities[i].ExchangeRate = dtoList[i].ExchangeRate;
        }

        return await _transactionRepository.ExecuteInTransactionAsync(() => SaveBatchAsync(entities, dtoList, userId));
    }

    /// <summary>One unsaved row per DTO, in the same order; throws listing every category the user can't use.</summary>
    private static List<Transaction> BuildBatchEntities(List<CreateTransactionDto> dtoList, HashSet<int> accessibleCategoryIds, Guid userId)
    {
        var invalid = dtoList.Where(d => !accessibleCategoryIds.Contains(d.CategoryId))
            .Select(d => $"Category with ID {d.CategoryId} does not exist")
            .ToList();
        if (invalid.Count > 0)
            throw new ValidationException($"Validation errors during batch creation: {string.Join(", ", invalid)}");

        return dtoList.Select(dto =>
        {
            var entity = dto.ToEntity();
            entity.UserId = userId;
            entity.CategoryId = dto.CategoryId;
            entity.Category = null!;
            return entity;
        }).ToList();
    }

    /// <summary>Saves the batch rows, their tags and their balance changes (called inside the database transaction).</summary>
    private async Task<IEnumerable<Transaction>> SaveBatchAsync(List<Transaction> entities, List<CreateTransactionDto> dtoList, Guid userId)
    {
        var saved = (await _transactionRepository.AddRangeAsync(entities)).ToList();

        for (int i = 0; i < saved.Count; i++)
        {
            if (dtoList[i].TagIds?.Any() == true)
                await _tagService.AssociateTagsWithTransactionAsync(saved[i].Id, dtoList[i].TagIds);

            if (dtoList[i].AccountId > 0)
                await _balanceService.ApplyTransactionAsync(dtoList[i].AccountId, MoneyAmounts.Of(saved[i]), saved[i].Type, userId);
        }

        return saved;
    }

    public async Task<Transaction> UpdateTransactionAsync(long id, UpdateTransactionDto updateTransactionDto, Guid userId)
    {
        var existingTransaction = await _transactionRepository.GetByIdAsync(id)
            ?? throw new EntityNotFoundException(typeof(Transaction), id);

        if (existingTransaction.UserId != userId)
            throw new UnauthorizedException("You are not authorized to update this Transaction");

        // Editing one leg would desync the pair; transfers are deleted (both legs) and recreated instead
        if (existingTransaction.TransferPairId != null)
            throw new ValidationException("Transfer transactions cannot be edited. Delete the transfer and create it again.");

        _ = await _categoryService.GetCategoryByIdAsync(updateTransactionDto.CategoryId, userId)
            ?? throw new ValidationException($"Category with ID {updateTransactionDto.CategoryId} does not exist or is not accessible");

        await EnsureTagsAccessibleAsync(updateTransactionDto.TagIds, userId);

        if (updateTransactionDto.AccountId > 0)
        {
            await _balanceService.EnsureAccountAccessibleAsync(updateTransactionDto.AccountId, userId);
            if (_currencyConverter != null)
            {
                var accountCurrency = await _currencyConverter.GetAccountCurrencyAsync(updateTransactionDto.AccountId, userId);
                var side = await _currencyConverter.ResolveAsync(updateTransactionDto.Amount, updateTransactionDto.Currency, accountCurrency,
                    updateTransactionDto.TransactionDate, updateTransactionDto.OriginalAmount, updateTransactionDto.OriginalCurrency, updateTransactionDto.ExchangeRate);
                updateTransactionDto.OriginalAmount = side.OriginalAmount;
                updateTransactionDto.OriginalCurrency = side.OriginalCurrency;
                updateTransactionDto.ExchangeRate = side.ExchangeRate;
            }
        }

        var originalAccountId = existingTransaction.AccountId;
        var originalAmounts = MoneyAmounts.Of(existingTransaction);
        var originalType = existingTransaction.Type;

        // Persist every field the balance math uses, so a later delete/edit reverses exactly what was applied
        existingTransaction.Amount = updateTransactionDto.Amount;
        existingTransaction.Currency = updateTransactionDto.Currency;
        existingTransaction.Type = updateTransactionDto.Type;
        existingTransaction.OriginalAmount = updateTransactionDto.OriginalAmount;
        existingTransaction.OriginalCurrency = updateTransactionDto.OriginalCurrency;
        existingTransaction.ExchangeRate = updateTransactionDto.ExchangeRate;
        existingTransaction.Description = updateTransactionDto.Description;
        existingTransaction.TransactionDate = updateTransactionDto.TransactionDate.ToUniversalTime();
        existingTransaction.CategoryId = updateTransactionDto.CategoryId;
        existingTransaction.AccountId = updateTransactionDto.AccountId;
        existingTransaction.Notes = updateTransactionDto.Notes;
        existingTransaction.UpdatedAt = DateTimeOffset.UtcNow;


        return await _transactionRepository.ExecuteInTransactionAsync(async () =>
        {
            if (updateTransactionDto.TagIds != null)
            {
                if (updateTransactionDto.TagIds.Any())
                    await _tagService.AssociateTagsWithTransactionAsync(id, updateTransactionDto.TagIds);
                else
                    await _tagService.RemoveTagsFromTransactionAsync(id);
            }

            if (originalAccountId > 0)
                await _balanceService.ReverseTransactionAsync(originalAccountId, originalAmounts, originalType, userId);

            if (updateTransactionDto.AccountId > 0)
                await _balanceService.ApplyTransactionAsync(updateTransactionDto.AccountId, MoneyAmounts.Of(existingTransaction), updateTransactionDto.Type, userId);

            await _transactionRepository.UpdateAsync(existingTransaction);
            return existingTransaction;
        });
    }

    public async Task<IReadOnlyList<CurrencyMismatchDto>> FindCurrencyMismatchesAsync(Guid userId)
    {
        // OriginalCurrency is stored as a number and the other currencies as text, so the database compares only
        // the text columns; whether a stored account amount exists is checked here
        var candidates = await _transactionRepository.GetQueryable()
            .Where(t => t.UserId == userId && t.AccountId > 0 && t.TransferPairId == null
                        && t.Account != null && t.Currency != t.Account.Currency)
            .OrderByDescending(t => t.TransactionDate)
            .Select(t => new
            {
                t.Id, t.Description, t.TransactionDate, t.Amount, t.Currency, t.AccountId,
                AccountName = t.Account.Name, AccountCurrency = t.Account.Currency, t.OriginalAmount, t.OriginalCurrency
            })
            .Take(500)
            .ToListAsync();
        var rows = candidates
            .Where(t => !(t.OriginalAmount != null && t.OriginalCurrency == t.AccountCurrency))
            .Take(200)
            .ToList();

        var result = new List<CurrencyMismatchDto>();
        foreach (var r in rows)
        {
            decimal? suggested = null;
            if (_currencyConverter != null)
            {
                try
                {
                    suggested = (await _currencyConverter.ResolveAsync(r.Amount, r.Currency, r.AccountCurrency, r.TransactionDate, null, null, null)).OriginalAmount;
                }
                catch (ExchangeRateUnavailableException)
                {
                    // shown without a suggestion; the user can edit it by hand
                }
            }
            result.Add(new CurrencyMismatchDto
            {
                Id = r.Id,
                Description = r.Description,
                TransactionDate = r.TransactionDate,
                Amount = r.Amount,
                Currency = r.Currency.ToString(),
                AccountId = r.AccountId,
                AccountName = r.AccountName,
                AccountCurrency = r.AccountCurrency.ToString(),
                AppliedAmount = new MoneyAmounts(r.Amount, r.Currency, r.OriginalAmount, r.OriginalCurrency).In(r.AccountCurrency),
                SuggestedAccountAmount = suggested,
            });
        }
        return result;
    }

    public async Task<int> FixCurrencyMismatchesAsync(Guid userId, IEnumerable<long> transactionIds)
    {
        var wanted = transactionIds.ToHashSet();
        var fixable = (await FindCurrencyMismatchesAsync(userId))
            .Where(m => wanted.Contains(m.Id) && m.SuggestedAccountAmount != null)
            .ToList();

        var fixedCount = 0;
        foreach (var mismatch in fixable)
        {
            var t = await _transactionRepository.GetByIdAsync(mismatch.Id);
            if (t == null)
                continue;
            // The normal edit path: reverses the 1:1 effect, converts, applies the converted amount
            await UpdateTransactionAsync(t.Id, new UpdateTransactionDto
            {
                Description = t.Description,
                Amount = t.Amount,
                Currency = t.Currency,
                Type = t.Type,
                TransactionDate = t.TransactionDate,
                CategoryId = t.CategoryId,
                AccountId = t.AccountId,
                Notes = t.Notes,
                TagIds = null!,
            }, userId);
            fixedCount++;
        }
        return fixedCount;
    }

    /// <summary>
    /// Sets the account-currency amount on a new transaction whose currency differs from its account's
    /// (see <see cref="ITransactionCurrencyConverter"/>), so the balance never moves 1:1 across currencies.
    /// </summary>
    private async Task FillAccountSideAsync(CreateTransactionDto dto, Guid userId)
    {
        if (_currencyConverter == null || dto.AccountId <= 0)
            return;
        var accountCurrency = await _currencyConverter.GetAccountCurrencyAsync(dto.AccountId, userId);
        var side = await _currencyConverter.ResolveAsync(dto.Amount, dto.Currency, accountCurrency, dto.Date,
            dto.OriginalAmount, dto.OriginalCurrency, dto.ExchangeRate);
        dto.OriginalAmount = side.OriginalAmount;
        dto.OriginalCurrency = side.OriginalCurrency;
        dto.ExchangeRate = side.ExchangeRate;
    }

    public async Task<bool> DeleteTransactionAsync(long id, Guid userId)
    {
        var transaction = await _transactionRepository.FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new EntityNotFoundException(typeof(Transaction), id);

        if (transaction.UserId != userId)
            throw new UnauthorizedException("You are not authorized to delete this Transaction");

        // A transfer is two rows; deleting one leg must remove and reverse both
        var toDelete = new List<Transaction> { transaction };
        if (transaction.TransferPairId != null)
        {
            var pairId = transaction.TransferPairId;
            var legs = await _transactionRepository.FindAsync(t => t.TransferPairId == pairId && t.UserId == userId);
            toDelete.AddRange(legs.Where(l => l.Id != transaction.Id));
        }

        return await _transactionRepository.ExecuteInTransactionAsync(async () =>
        {
            foreach (var leg in toDelete)
            {
                if (leg.AccountId > 0)
                {
                    await _balanceService.ReverseTransactionAsync(leg.AccountId, MoneyAmounts.Of(leg), leg.Type, userId);
                }

                await _transactionRepository.DeleteAsync(leg);
            }

            return true;
        });
    }

    public async Task<IEnumerable<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm)
        => await _transactionRepository.SearchTransactionsAsync(userId, searchTerm);

    public async Task<string> ExportTransactionsToCsvAsync(TransactionFilterSpecification filter)
    {
        var transactions = await filter.ApplyTo(_transactionRepository.GetQueryable())
            .Include(t => t.Category)
            .OrderByDescending(t => t.TransactionDate)
            .ToListAsync();

        var csv = new StringBuilder();
        csv.AppendLine("Date,Description,Amount,Type,Category,Currency,Notes,Voice Generated");

        foreach (var t in transactions)
        {
            csv.AppendLine(string.Join(",",
                $"{t.TransactionDate:yyyy-MM-dd HH:mm:ss}",
                CsvField(t.Description),
                t.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                t.Type.ToString(),
                CsvField(t.Category?.Name ?? "Uncategorized"),
                t.Currency.ToString(),
                CsvField(t.Notes ?? ""),
                t.IsVoiceGenerated.ToString()));
        }

        return csv.ToString();
    }

    public async Task<byte[]> ExportTransactionsToExcelAsync(TransactionFilterSpecification filter)
        => Encoding.UTF8.GetBytes(await ExportTransactionsToCsvAsync(filter));

    /// <summary>
    /// Quotes a user-supplied CSV field: doubles embedded quotes, and prefixes values that a spreadsheet
    /// would execute as a formula (=, +, -, @, tab, CR) with an apostrophe (CSV/formula injection).
    /// </summary>
    internal static string CsvField(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Length > 0 && "=+-@\t\r".Contains(text[0]))
            text = "'" + text;

        return $"\"{text.Replace("\"", "\"\"")}\"";
    }

    private async Task EnsureTagsAccessibleAsync(List<int>? tagIds, Guid userId)
    {
        if (tagIds == null || !tagIds.Any())
            return;

        var distinct = tagIds.Distinct().ToList();
        var validTags = await _tagService.GetTagsByIdsAsync(distinct, userId);
        if (validTags.Count() != distinct.Count)
            throw new ValidationException("One or more tags are invalid or do not exist");
    }
}
