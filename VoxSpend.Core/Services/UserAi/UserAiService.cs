using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using NLog;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services.UserAi
{
    /// <inheritdoc />
    public class UserAiService : IUserAiService
    {
        public const string AllowServerKeyConfigKey = "AiSettings:AllowServerKeyForUsers";
        public const string DailyLimitConfigKey = "AiSettings:DailyServerRequestLimit";
        internal const int MinKeyLength = 8;
        internal const int MaxKeyLength = 512;

        private const string KeyCheckPrompt = "You check that an API key works. Reply with exactly this JSON and nothing else: {\"ok\": true}";

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly IAiServiceProvider _aiProvider;
        private readonly IUserAiCredentialRepository _repository;
        private readonly IApiKeyProtector _protector;
        private readonly bool _allowServerKey;
        private readonly int _dailyLimit;
        private readonly IAiDailyUsageRepository? _usage;
        private readonly TimeProvider _time;

        /// <param name="usage">Where daily counts are kept; null = no daily limit.</param>
        public UserAiService(
            IAiServiceProvider aiProvider,
            IUserAiCredentialRepository repository,
            IApiKeyProtector protector,
            IConfiguration configuration,
            IAiDailyUsageRepository? usage = null,
            TimeProvider? time = null)
        {
            _aiProvider = aiProvider;
            _repository = repository;
            _protector = protector;
            _allowServerKey = configuration.GetValue(AllowServerKeyConfigKey, true);
            _dailyLimit = Math.Max(0, configuration.GetValue(DailyLimitConfigKey, 0));
            _usage = usage;
            _time = time ?? TimeProvider.System;
        }

        private bool HasDailyLimit => _dailyLimit > 0 && _usage != null;

        private DateOnly Today => DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);

        public async Task<IAiService> GetAsync(Guid userId, AiSelection? selection = null)
        {
            var choice = await ResolveAsync(userId, selection);
            if (choice.IsUserKey)
                return _aiProvider.GetWithKey(choice.Provider, choice.UserApiKey!, choice.Model);

            var serverProvider = choice.Provider;
            if (AiProviders.All.Contains(serverProvider)
                && !_aiProvider.GetAvailableProviders().Any(p => p.Name == serverProvider))
            {
                // The provider's own message names configuration keys: for the operator's log, not the user
                Log.Warn("No server API key for AI provider {Provider}; the user has no key of their own", serverProvider);
                throw new AiProviderUnavailableException(_protector.IsConfigured
                    ? "AI isn't set up on this server yet. Add your own API key in Settings → AI."
                    : "AI isn't set up on this server yet. You can still add transactions manually.");
            }

            return _aiProvider.Get(selection?.Provider, selection?.Model);
        }

        public async Task<UserAiChoice> ResolveAsync(Guid userId, AiSelection? selection = null)
        {
            var requested = NormalizeProvider(selection?.Provider);
            var credentials = await _repository.GetForUserAsync(userId);

            var credential = requested != null
                ? credentials.FirstOrDefault(c => c.Provider == requested)
                : credentials.FirstOrDefault(c => c.IsDefault) ?? credentials.FirstOrDefault();

            if (credential != null)
            {
                var apiKey = Decrypt(userId, credential);
                var model = string.IsNullOrWhiteSpace(selection?.Model) ? credential.ModelName : selection!.Model;
                return new UserAiChoice(credential.Provider, apiKey, model);
            }

            if (!_allowServerKey)
                throw new AiProviderUnavailableException("Add your own AI API key in Settings → AI to use this feature.");

            return new UserAiChoice(requested ?? _aiProvider.DefaultProvider, null,
                string.IsNullOrWhiteSpace(selection?.Model) ? null : selection.Model);
        }

        public async Task<AiUsageLease> ReserveAsync(Guid userId, AiSelection? selection = null)
        {
            if (!HasDailyLimit)
                return default;

            var choice = await ResolveAsync(userId, selection);
            if (choice.IsUserKey)
                return default;

            var day = Today;
            if (!await _usage!.TryIncrementAsync(userId, day, _dailyLimit))
            {
                Log.Info("Daily AI limit reached for user {UserId}", userId);
                throw new AiDailyLimitExceededException(
                    $"You've used today's {_dailyLimit} free AI requests. They reset at 00:00 UTC."
                    + (_protector.IsConfigured ? " To keep going now, add your own API key in Settings → AI." : ""));
            }

            return new AiUsageLease(() => _usage.DecrementAsync(userId, day));
        }

        public async Task<UserAiSettingsDto> GetSettingsAsync(Guid userId)
        {
            var credentials = await _repository.GetForUserAsync(userId);
            var serverAvailable = _allowServerKey &&
                _aiProvider.GetAvailableProviders().Any(p => p.Name == _aiProvider.DefaultProvider);

            var limited = serverAvailable && HasDailyLimit;
            return new UserAiSettingsDto(
                _protector.IsConfigured,
                serverAvailable,
                AiProviders.All.Select(p => new UserAiProviderDto(p, _aiProvider.DefaultModelFor(p))).ToList(),
                credentials.Select(ToDto).ToList(),
                limited ? _dailyLimit : null,
                limited ? await _usage!.GetCountAsync(userId, Today) : 0);
        }

        public async Task<UserAiKeyDto> SaveKeyAsync(Guid userId, string provider, SaveUserAiKeyDto request)
        {
            if (!_protector.IsConfigured)
                throw new ValidationException("Saving your own API key is not enabled on this server.");

            var name = NormalizeProvider(provider);
            if (name == null || !AiProviders.All.Contains(name))
                throw new ValidationException($"Unknown AI provider '{provider}'. Supported: {string.Join(", ", AiProviders.All)}.");

            var apiKey = request.ApiKey?.Trim() ?? string.Empty;
            if (apiKey.Length < MinKeyLength || apiKey.Length > MaxKeyLength || apiKey.Any(c => c is < '!' or > '~'))
                throw new ValidationException("That doesn't look like an API key.");

            var model = string.IsNullOrWhiteSpace(request.ModelName) ? null : request.ModelName.Trim();
            if (model != null && !AiServiceProvider.IsValidModelName(model))
                throw new ValidationException($"'{model}' is not a valid model name.");

            // Only keep keys that work: one tiny request with the key and model the user gave
            var service = _aiProvider.GetWithKey(name, apiKey, model);
            var reply = await service.ProcessAsync<KeyCheckReply>("ping", KeyCheckPrompt, 0f, 300);
            if (reply == null)
            {
                Log.Info("User AI key check failed for provider {Provider}", name);
                throw new ValidationException($"Could not use this key with {name} (model {service.Model}). Check the key, the model name and your account's credit.");
            }

            var saved = await _repository.UpsertAsync(new UserAiCredential
            {
                UserId = userId,
                Provider = name,
                EncryptedApiKey = _protector.Protect(apiKey, Context(userId, name)),
                KeyHint = Hint(apiKey),
                ModelName = model,
            }, request.MakeDefault);

            Log.Info("User saved an AI key for provider {Provider}", name);
            return ToDto(saved);
        }

        public Task<bool> DeleteKeyAsync(Guid userId, string provider) =>
            NormalizeProvider(provider) is { } name ? _repository.DeleteAsync(userId, name) : Task.FromResult(false);

        public Task<bool> SetDefaultAsync(Guid userId, string provider) =>
            NormalizeProvider(provider) is { } name ? _repository.SetDefaultAsync(userId, name) : Task.FromResult(false);

        private string Decrypt(Guid userId, UserAiCredential credential)
        {
            try
            {
                return _protector.Unprotect(credential.EncryptedApiKey, Context(userId, credential.Provider));
            }
            catch (Exception ex) when (ex is CryptographicException or InvalidOperationException)
            {
                Log.Warn("Saved AI key for provider {Provider} could not be decrypted", credential.Provider);
                throw new AiProviderUnavailableException(
                    $"Your saved {credential.Provider} API key can't be used any more. Please enter it again in Settings → AI.");
            }
        }

        private UserAiKeyDto ToDto(UserAiCredential c) => new(
            c.Provider,
            c.KeyHint,
            c.ModelName,
            c.ModelName ?? _aiProvider.DefaultModelFor(c.Provider),
            c.IsDefault,
            c.UpdatedAt);

        internal static string Context(Guid userId, string provider) => $"user-ai-key:{userId:N}:{provider}";

        /// <summary>The last 4 characters, enough to recognise a key without revealing it.</summary>
        internal static string Hint(string apiKey) => apiKey.Length <= 4 ? new string('•', apiKey.Length) : apiKey[^4..];

        private static string? NormalizeProvider(string? provider) =>
            string.IsNullOrWhiteSpace(provider) ? null : provider.Trim().ToLowerInvariant();

        private sealed record KeyCheckReply(bool Ok);
    }
}
