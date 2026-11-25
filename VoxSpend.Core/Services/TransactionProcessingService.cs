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
        private readonly IAccountService _accountService;

        public TransactionProcessingService(
            IAiService aiService, 
            IVoiceService voiceService, 
            IUserService userService,
            IAccountService accountService)
        {
            _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
            _voiceService = voiceService ?? throw new ArgumentNullException(nameof(voiceService));
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _logger = LogManager.GetCurrentClassLogger();
        }

        /// <summary>
        /// Extracts a single transaction from the provided text
        /// </summary>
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
                
                // Set default AccountId if not provided or invalid (0)
                if (result.AccountId <= 0)
                {
                    var defaultAccount = await _accountService.GetDefaultAccountAsync(userId);
                    if (defaultAccount != null)
                    {
                        result.AccountId = defaultAccount.Id;
                    }
                    else
                    {
                        // If no default account exists, use the first available account
                        var accounts = await _accountService.GetUserAccountsAsync(userId);
                        var firstAccount = accounts.FirstOrDefault();
                        if (firstAccount != null)
                        {
                            result.AccountId = firstAccount.Id;
                        }
                        else
                        {
                            // This should not happen in a properly set up system, but as a fallback
                            // No account: leave unset (0) rather than guessing an id that may belong to another user
                            _logger.Warn("No accounts found for user {userId}; transaction will have no account.", userId);
                            result.AccountId = 0;
                        }
                    }
                }
                
                _logger.Debug("AI processed transaction: {description} on {date}, AccountId: {accountId}", 
                    result.Description, result.Date, result.AccountId);
            }
            return result;
        }

        /// <summary>
        /// Extracts multiple transactions from the provided text
        /// </summary>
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
                // Get default account once for all transactions to avoid multiple DB calls
                int defaultAccountId = 0; // 0 = no account; never guess another user's account id
                var defaultAccount = await _accountService.GetDefaultAccountAsync(userId);
                if (defaultAccount != null)
                {
                    defaultAccountId = defaultAccount.Id;
                }
                else
                {
                    // If no default account exists, use the first available account
                    var accounts = await _accountService.GetUserAccountsAsync(userId);
                    var firstAccount = accounts.FirstOrDefault();
                    if (firstAccount != null)
                    {
                        defaultAccountId = firstAccount.Id;
                    }
                    else
                    {
                        _logger.Warn("No accounts found for user {userId}; transactions will have no account.", userId);
                    }
                }

                // Apply currency and default AccountId to all transactions
                var processedResult = result.Select(transaction => 
                {
                    transaction.Currency = user.DefaultCurrency;
                    
                    // Set default AccountId if not provided or invalid (0)
                    if (transaction.AccountId <= 0)
                    {
                        transaction.AccountId = defaultAccountId;
                    }
                    
                    _logger.Debug("AI processed transaction: {description} on {date}, AccountId: {accountId}", 
                        transaction.Description, transaction.Date, transaction.AccountId);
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