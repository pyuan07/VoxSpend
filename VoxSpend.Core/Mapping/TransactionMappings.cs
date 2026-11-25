using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Mapping;

public static class TransactionMappings
{
    /// <summary>
    /// Category, Account and TransactionTags.Tag should be loaded; missing navigations map to empty values.
    /// </summary>
    public static TransactionDto ToDto(this Transaction transaction) => new()
    {
        Id = transaction.Id,
        Description = transaction.Description,
        Amount = transaction.Amount,
        Currency = transaction.Currency,
        TransactionDate = transaction.TransactionDate,
        Type = transaction.Type,
        CategoryId = transaction.CategoryId,
        CategoryName = transaction.Category?.Name ?? string.Empty,
        CategoryIcon = transaction.Category?.Icon ?? string.Empty,
        CategoryColor = transaction.Category?.Color ?? string.Empty,
        CategorySymbol = transaction.Category?.Symbol ?? string.Empty,
        AccountId = transaction.AccountId,
        AccountName = transaction.Account?.Name,
        Notes = transaction.Notes,
        OriginalVoiceText = transaction.OriginalVoiceText,
        ProcessedText = transaction.ProcessedText,
        VoiceProvider = transaction.VoiceProvider,
        IsVoiceGenerated = transaction.IsVoiceGenerated,
        MerchantName = transaction.MerchantName,
        Location = transaction.Location,
        Tags = transaction.TransactionTags
            .Where(tt => tt.Tag != null)
            .Select(tt => tt.Tag.ToDto())
            .ToList(),
        ReceiptImageUrl = transaction.ReceiptImageUrl,
        ReceiptOcrText = transaction.ReceiptOcrText,
        TransferPairId = transaction.TransferPairId,
        ExchangeRate = transaction.ExchangeRate,
        OriginalAmount = transaction.OriginalAmount,
        OriginalCurrency = transaction.OriginalCurrency,
        CreatedAt = transaction.CreatedAt,
        UpdatedAt = transaction.UpdatedAt
    };

    /// <summary>
    /// Creates a new, unsaved transaction. Owner (UserId) and tags are set by the caller;
    /// the date is normalised to UTC.
    /// </summary>
    public static Transaction ToEntity(this CreateTransactionDto dto) => new()
    {
        Description = dto.Description,
        Amount = dto.Amount,
        Currency = dto.Currency,
        Type = dto.Type,
        TransactionDate = dto.Date.ToUniversalTime(),
        CategoryId = dto.CategoryId,
        AccountId = dto.AccountId,
        Notes = dto.Notes,
        OriginalVoiceText = dto.OriginalVoiceText,
        ProcessedText = dto.ProcessedText,
        VoiceProvider = dto.VoiceProvider,
        IsVoiceGenerated = dto.IsVoiceGenerated,
        IsFromRecurring = dto.IsFromRecurring,
        RecurringTransactionId = dto.RecurringTransactionId,
        MerchantName = dto.MerchantName,
        Location = dto.Location,
        ReceiptImageUrl = dto.ReceiptImageUrl,
        ReceiptOcrText = dto.ReceiptOcrText,
        TransferPairId = dto.TransferPairId,
        ExchangeRate = dto.ExchangeRate,
        OriginalAmount = dto.OriginalAmount,
        OriginalCurrency = dto.OriginalCurrency
    };
}
