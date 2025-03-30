using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces
{
    public interface ITransactionProcessingService
    {
        Task<CreateTransactionDto?> ExtractTransactionDetailsAsync(string text, Guid userId);
        Task<IEnumerable<CreateTransactionDto>?> ExtractMultipleTransactionsAsync(string text, Guid userId);
        Task<IEnumerable<CreateTransactionDto>?> ExtractMultipleTransactionsWithSpeechAsync(Stream audioStream, Guid userId, string language = null);
    }
}
