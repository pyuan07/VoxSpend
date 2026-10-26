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
        var category = await _categoryService.GetCategoryByIdAsync(createTransactionDto.CategoryId)
            ?? throw new ValidationException($"Category with ID {createTransactionDto.CategoryId} does not exist");

        if (createTransactionDto.TagIds?.Any() == true)
        {
            var validTags = await _tagService.GetTagsByIdsAsync(createTransactionDto.TagIds, userId);
            if (validTags.Count() != createTransactionDto.TagIds.Count)
                throw new ValidationException("One or more tags are invalid or do not exist");
        }

        var transactionEntity = createTransactionDto.MapTo<CreateTransactionDto, Transaction>(_mapper);
        transactionEntity.UserId = userId;
        transactionEntity.CategoryId = category.Id;
        transactionEntity.Category = null;

        var createdTransaction = await _transactionRepository.AddAsync(transactionEntity);

        if (createTransactionDto.TagIds?.Any() == true)
            await _tagService.AssociateTagsWithTransactionAsync(createdTransaction.Id, createTransactionDto.TagIds);

        if (createTransactionDto.AccountId > 0)
        {
            var amount = _balanceService.ResolveBalanceAmount(createTransactionDto.OriginalAmount, createdTransaction.Amount);
            await _balanceService.ApplyTransactionAsync(createTransactionDto.AccountId, amount, createdTransaction.Type, userId);
        }

        return createdTransaction;
    }

    public async Task<IEnumerable<Transaction>> CreateTransactionByBatchAsync(
        IEnumerable<CreateTransactionDto> createTransactionDtos, Guid userId)
    {
        if (createTransactionDtos == null || !createTransactionDtos.Any())
            throw new ValidationException("No transactions provided for batch creation");

        var dtoList = createTransactionDtos.ToList();
        var validationErrors = new List<string>();
        var entities = new List<Transaction>();

        var uniqueCategoryIds = dtoList.Select(dto => dto.CategoryId).Distinct().ToList();
        var categoryExists = new Dictionary<int, bool>();
        foreach (var categoryId in uniqueCategoryIds)
        {
            var category = await _categoryService.GetCategoryByIdAsync(categoryId);
            categoryExists[categoryId] = category != null;
        }

        foreach (var dto in dtoList)
        {
            if (!categoryExists[dto.CategoryId])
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

        var saved = (await _transactionRepository.AddRangeAsync(entities)).ToList();

        for (int i = 0; i < saved.Count; i++)
        {
            if (dtoList[i].AccountId > 0)
            {
                var amount = _balanceService.ResolveBalanceAmount(dtoList[i].OriginalAmount, saved[i].Amount);
                await _balanceService.ApplyTransactionAsync(dtoList[i].AccountId, amount, saved[i].Type, userId);
            }
        }

        return saved;
    }

    public async Task<Transaction> UpdateTransactionAsync(long id, UpdateTransactionDto updateTransactionDto, Guid userId)
    {
        var existingTransaction = await _transactionRepository.GetByIdAsync(id)
            ?? throw new EntityNotFoundException(typeof(Transaction), id);

        if (existingTransaction.UserId != userId)
            throw new UnauthorizedException("You are not authorized to update this Transaction");

        var category = await _categoryService.GetCategoryByIdAsync(updateTransactionDto.CategoryId)
            ?? throw new ValidationException($"Category with ID {updateTransactionDto.CategoryId} does not exist or is not accessible");

        if (updateTransactionDto.TagIds?.Any() == true)
        {
            var validTags = await _tagService.GetTagsByIdsAsync(updateTransactionDto.TagIds, userId);
            if (validTags.Count() != updateTransactionDto.TagIds.Count)
                throw new ValidationException("One or more tags are invalid or do not exist");
        }

        var originalAccountId = existingTransaction.AccountId;
        var originalAmount = _balanceService.ResolveBalanceAmount(existingTransaction.OriginalAmount, existingTransaction.Amount);
        var originalType = existingTransaction.Type;

        existingTransaction.Amount = updateTransactionDto.Amount;
        existingTransaction.Description = updateTransactionDto.Description;
        existingTransaction.TransactionDate = updateTransactionDto.TransactionDate.ToUniversalTime();
        existingTransaction.CategoryId = updateTransactionDto.CategoryId;
        existingTransaction.AccountId = updateTransactionDto.AccountId;
        existingTransaction.Notes = updateTransactionDto.Notes;
        existingTransaction.UpdatedAt = DateTimeOffset.UtcNow;

        if (updateTransactionDto.TagIds != null)
        {
            if (updateTransactionDto.TagIds.Any())
                await _tagService.AssociateTagsWithTransactionAsync(id, updateTransactionDto.TagIds);
            else
                await _tagService.RemoveTagsFromTransactionAsync(id);
        }

        var newAmount = _balanceService.ResolveBalanceAmount(updateTransactionDto.OriginalAmount, updateTransactionDto.Amount);

        if (originalAccountId > 0 && updateTransactionDto.AccountId > 0)
        {
            await _balanceService.ReverseTransactionAsync(originalAccountId, originalAmount, originalType, userId);
            await _balanceService.ApplyTransactionAsync(updateTransactionDto.AccountId, newAmount, updateTransactionDto.Type, userId);
        }
        else if (originalAccountId > 0)
        {
            await _balanceService.ReverseTransactionAsync(originalAccountId, originalAmount, originalType, userId);
        }
        else if (updateTransactionDto.AccountId > 0)
        {
            await _balanceService.ApplyTransactionAsync(updateTransactionDto.AccountId, newAmount, updateTransactionDto.Type, userId);
        }

        await _transactionRepository.UpdateAsync(existingTransaction);
        return existingTransaction;
    }

    public async Task<bool> DeleteTransactionAsync(long id, Guid userId)
    {
        var transaction = await _transactionRepository.FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new EntityNotFoundException(typeof(Transaction), id);

        if (transaction.UserId != userId)
            throw new UnauthorizedException("You are not authorized to delete this Transaction");

        if (transaction.AccountId > 0)
        {
            var reversalAmount = _balanceService.ResolveBalanceAmount(transaction.OriginalAmount, transaction.Amount);
            await _balanceService.ReverseTransactionAsync(transaction.AccountId, reversalAmount, transaction.Type, userId);
        }

        await _transactionRepository.DeleteAsync(transaction);
        return true;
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
            csv.AppendLine($"{t.TransactionDate:yyyy-MM-dd HH:mm:ss}," +
                           $"\"{t.Description}\"," +
                           $"{t.Amount}," +
                           $"{t.Type}," +
                           $"\"{t.Category?.Name ?? "Uncategorized"}\"," +
                           $"{t.Currency}," +
                           $"\"{t.Notes ?? ""}\"," +
                           $"{t.IsVoiceGenerated}");
        }

        return csv.ToString();
    }

    public async Task<byte[]> ExportTransactionsToExcelAsync(TransactionFilterSpecification filter)
        => Encoding.UTF8.GetBytes(await ExportTransactionsToCsvAsync(filter));
}
