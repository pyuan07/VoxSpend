using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VoxSpend.Core.AiPrompts;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Service for extracting transactions from text using AI
    /// </summary>
    public class TransactionProcessingService : ITransactionProcessingService
    {
        //add logger
        private readonly ILogger _logger;
        private readonly IAiService _aiService;
        private readonly IVoiceService _voiceService;
        private readonly IUserService _userService;

        public TransactionProcessingService(
            IAiService aiService, 
            IVoiceService voiceService, 
            IUserService userService)
        {
            _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
            _voiceService = voiceService ?? throw new ArgumentNullException(nameof(voiceService));
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _logger = LogManager.GetCurrentClassLogger();
        }

        /// <summary>
        /// Extracts a single transaction from the provided text
        /// </summary>
        public async Task<CreateTransactionDto?> ExtractTransactionDetailsAsync(string text, Guid userId)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Text cannot be empty", nameof(text));

            var user = await _userService.GetUserByIdAsync(userId);
            var result = await _aiService.ProcessAsync<CreateTransactionDto>(text, AiTransactionPrompts.TransactionExtraction, 0.0f, 2048);
            if(result != null)
            {
                result.Currency = user.DefaultCurrency;
                _logger.Debug("AI processed transaction: {description} on {date}", result.Description, result.Date);
            }
            return result;
        }

        /// <summary>
        /// Extracts multiple transactions from the provided text
        /// </summary>
        public async Task<IEnumerable<CreateTransactionDto>> ExtractMultipleTransactionsAsync(string text, Guid userId)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Text cannot be empty", nameof(text));

            var user = await _userService.GetUserByIdAsync(userId);
            var result = await _aiService.ProcessCollectionAsync<CreateTransactionDto>(text, AiTransactionPrompts.MultipleTransactionsExtraction, 0.0f, 4096);

            if (result != null)
            {
                // Apply currency to all transactions
                var processedResult = result.Select(transaction => 
                {
                    transaction.Currency = user.DefaultCurrency;
                    _logger.Debug("AI processed transaction: {description} on {date}", transaction.Description, transaction.Date);
                    return transaction;
                }).ToList();
                
                return processedResult;
            }

            return Enumerable.Empty<CreateTransactionDto>();
        }


        public async Task<IEnumerable<CreateTransactionDto>?> ExtractMultipleTransactionsWithSpeechAsync(Stream audioStream, Guid userId, string language = "en")
        {
            _logger.Debug("TransactionProcessingService.ExtractTransactionDetailsAsync called");

            var transcription = await _voiceService.ConvertSpeechToTextAsync(audioStream, language);
            _logger.Debug("Speech: {transcription}", transcription);
            if (string.IsNullOrEmpty(transcription) || transcription.Contains("No speech detected in the audio."))
            {
                throw new InvalidOperationException("Speech not detected");
            }

            var result = await this.ExtractMultipleTransactionsAsync(transcription, userId);
            
            var user = await _userService.GetUserByIdAsync(userId);
            
            // Process transactions to set default timezone if needed
            if (result != null && user != null)
            {
                foreach (var transaction in result)
                {
                    if (transaction.Date.Offset == TimeSpan.Zero)
                    {
                        transaction.Date = transaction.Date.ToOffset(TimeSpan.FromHours(8)); // Default to UTC+8
                    }
                }
            }
            
            return result;
        }





    }
}