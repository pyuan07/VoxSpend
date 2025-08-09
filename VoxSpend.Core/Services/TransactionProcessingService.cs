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
                _logger.Debug("AI processed transaction: {description} on {date}", result.Description, result.TransactionDate);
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
                    _logger.Debug("AI processed transaction: {description} on {date}", transaction.Description, transaction.TransactionDate);
                    return transaction;
                }).ToList();
                
                return processedResult;
            }

            return Enumerable.Empty<CreateTransactionDto>();
        }


        public async Task<IEnumerable<CreateTransactionDto>?> ExtractMultipleTransactionsWithSpeechAsync(Stream audioStream, Guid userId, string language = null)
        {
            if (string.IsNullOrEmpty(language))
            {
                var user = await _userService.GetUserByIdAsync(userId);
                language = user.DefaultLanguage;
            }

            var transcription = await _voiceService.ConvertSpeechToTextAsync(audioStream, language);
            _logger.Debug("Speech: {transcription}", transcription);
            if (string.IsNullOrEmpty(transcription) || transcription.Contains("No speech detected in the audio."))
            {
                throw new Exception("Speech not Detected");
            }

            var result = await this.ExtractMultipleTransactionsAsync(transcription, userId);
            
            // Populate voice processing fields for each transaction
            if (result != null)
            {
                var voiceProvider = _voiceService.GetType().Name.Replace("VoiceService", "").ToLower();
                
                foreach (var transaction in result)
                {
                    transaction.OriginalVoiceText = transcription;
                    transaction.ProcessedText = transcription; // Could be enhanced with AI processing
                    transaction.VoiceProvider = voiceProvider;
                    transaction.IsVoiceGenerated = true;
                    transaction.ConfidenceScore = CalculateConfidenceScore(transcription, transaction);
                }
            }
            
            return result;
        }

        /// <summary>
        /// Calculates confidence score based on transcription quality and transaction extraction
        /// </summary>
        private decimal CalculateConfidenceScore(string transcription, CreateTransactionDto transaction)
        {
            decimal confidence = 0.5m; // Base confidence
            
            // Boost confidence if transaction has clear amount
            if (transaction.Amount > 0)
                confidence += 0.2m;
                
            // Boost confidence if description is meaningful
            if (!string.IsNullOrEmpty(transaction.Description) && transaction.Description.Length > 3)
                confidence += 0.15m;
                
            // Boost confidence if transcription is clear (no common transcription errors)
            if (!transcription.Contains("um") && !transcription.Contains("uh") && transcription.Length > 10)
                confidence += 0.15m;
                
            return Math.Min(confidence, 1.0m);
        }




    }
}