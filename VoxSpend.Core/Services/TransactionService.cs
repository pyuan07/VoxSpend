using System.Text;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Filters;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services;

public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly ICategoryService _categoryService;
    private readonly ITagService _tagService;
    private readonly IAccountBalanceService _balanceService;
    private readonly IMapper _mapper;

    public TransactionService(
        ITransactionRepository transactionRepository,
        ICategoryService categoryService,
        ITagService tagService,
        IAccountBalanceService balanceService,
        IMapper mapper)
    {
        _transactionRepository = transactionRepository ?? throw new ArgumentNullException(nameof(transactionRepository));
        _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        _tagService = tagService ?? throw new ArgumentNullException(nameof(tagService));
        _balanceService = balanceService ?? throw new ArgumentNullException(nameof(balanceService));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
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
            .Select(e => e.MapTo<Transaction, TransactionDto>(_mapper))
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

    public async Task<Transaction> GetTransactionByIdAsync(int id, Guid userId)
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
            await _balanceService.EnsureAccountAccessibleAsync(createTransactionDto.AccountId, userId);

        var transactionEntity = createTransactionDto.MapTo<CreateTransactionDto, Transaction>(_mapper);
        transactionEntity.UserId = userId;
        transactionEntity.CategoryId = category.Id;
        transactionEntity.Category = null;

        return await _transactionRepository.ExecuteInTransactionAsync(async () =>
        {
            var createdTransaction = await _transactionRepository.AddAsync(transactionEntity);

            if (createTransactionDto.TagIds?.Any() == true)
                await _tagService.AssociateTagsWithTransactionAsync(createdTransaction.Id, createTransactionDto.TagIds);

            if (createTransactionDto.AccountId > 0)
            {
                var amount = _balanceService.ResolveBalanceAmount(createTransactionDto.OriginalAmount, createdTransaction.Amount);
                await _balanceService.ApplyTransactionAsync(createTransactionDto.AccountId, amount, createdTransaction.Type, userId);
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
        var validationErrors = new List<string>();
        var entities = new List<Transaction>();

        var accessibleCategoryIds = (await _categoryService.GetCategoriesAsync(userId)).Select(c => c.Id).ToHashSet();

        foreach (var dto in dtoList)
        {
            if (!accessibleCategoryIds.Contains(dto.CategoryId))
            {
                validationErrors.Add($"Category with ID {dto.CategoryId} does not exist");
                continue;
            }

            var entity = dto.MapTo<CreateTransactionDto, Transaction>(_mapper);
            entity.UserId = userId;
            entity.CategoryId = dto.CategoryId;
            entity.Category = null;
            entities.Add(entity);
        }

        if (validationErrors.Any())
            throw new ValidationException($"Validation errors during batch creation: {string.Join(", ", validationErrors)}");

        var allTagIds = dtoList.Where(d => d.TagIds != null).SelectMany(d => d.TagIds).Distinct().ToList();
        await EnsureTagsAccessibleAsync(allTagIds, userId);

        foreach (var accountId in dtoList.Where(d => d.AccountId > 0).Select(d => d.AccountId).Distinct())
            await _balanceService.EnsureAccountAccessibleAsync(accountId, userId);

        return await _transactionRepository.ExecuteInTransactionAsync(async () =>
        {
            var saved = (await _transactionRepository.AddRangeAsync(entities)).ToList();

            for (int i = 0; i < saved.Count; i++)
            {
                if (dtoList[i].TagIds?.Any() == true)
                    await _tagService.AssociateTagsWithTransactionAsync(saved[i].Id, dtoList[i].TagIds);

                if (dtoList[i].AccountId > 0)
                {
                    var amount = _balanceService.ResolveBalanceAmount(dtoList[i].OriginalAmount, saved[i].Amount);
                    await _balanceService.ApplyTransactionAsync(dtoList[i].AccountId, amount, saved[i].Type, userId);
                }
            }

            return (IEnumerable<Transaction>)saved;
        });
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
            await _balanceService.EnsureAccountAccessibleAsync(updateTransactionDto.AccountId, userId);

        var originalAccountId = existingTransaction.AccountId;
        var originalAmount = _balanceService.ResolveBalanceAmount(existingTransaction.OriginalAmount, existingTransaction.Amount);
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

        var newAmount = _balanceService.ResolveBalanceAmount(updateTransactionDto.OriginalAmount, updateTransactionDto.Amount);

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
                await _balanceService.ReverseTransactionAsync(originalAccountId, originalAmount, originalType, userId);

            if (updateTransactionDto.AccountId > 0)
                await _balanceService.ApplyTransactionAsync(updateTransactionDto.AccountId, newAmount, updateTransactionDto.Type, userId);

            await _transactionRepository.UpdateAsync(existingTransaction);
            return existingTransaction;
        });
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
                    var reversalAmount = _balanceService.ResolveBalanceAmount(leg.OriginalAmount, leg.Amount);
                    await _balanceService.ReverseTransactionAsync(leg.AccountId, reversalAmount, leg.Type, userId);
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
