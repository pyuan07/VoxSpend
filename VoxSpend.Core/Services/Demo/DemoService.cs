using Microsoft.Extensions.Logging;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services.Voices;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services.Demo;

public interface IDemoService
{
    /// <summary>Creates a private demo account with sample data and signs the visitor in to it.</summary>
    Task<(string Token, string RefreshToken)> StartAsync(CurrencyCode currency, string? language);
}

/// <summary>
/// "Try the demo": every visitor gets an account of their own, so visitors never see or change each other's
/// records. Expired ones are deleted when the next demo starts (no background job).
/// </summary>
public class DemoService : IDemoService
{
    private readonly DemoOptions _options;
    private readonly IUserRepository _users;
    private readonly IRepository<RecurringTransaction> _recurring;
    private readonly ITokenService _tokens;
    private readonly IRefreshTokenService _refreshTokens;
    private readonly TimeProvider _time;
    private readonly ILogger<DemoService> _logger;

    public DemoService(
        DemoOptions options,
        IUserRepository users,
        IRepository<RecurringTransaction> recurring,
        ITokenService tokens,
        IRefreshTokenService refreshTokens,
        TimeProvider time,
        ILogger<DemoService> logger)
    {
        _options = options;
        _users = users;
        _recurring = recurring;
        _tokens = tokens;
        _refreshTokens = refreshTokens;
        _time = time;
        _logger = logger;
    }

    public async Task<(string Token, string RefreshToken)> StartAsync(CurrencyCode currency, string? language)
    {
        if (!_options.Enabled)
            throw new DemoUnavailableException("The demo is not available on this server.");

        var now = _time.GetUtcNow();
        await DeleteExpiredAsync(now);

        if (await _users.CountAsync(u => u.Email.EndsWith(DemoAccounts.EmailSuffix)) >= _options.MaxActiveAccounts)
            throw new DemoUnavailableException("Too many people are trying the demo right now. Please try again later, or create a free account.");

        // Built once, outside the transaction, so a retried attempt saves the same rows
        var user = DemoData.CreateUser(currency, SpeechLanguages.Normalize(language) ?? "en", now);
        await _users.ExecuteInTransactionAsync(async () =>
        {
            await _users.AddAsync(user);
            await _recurring.AddRangeAsync(DemoData.CreateRecurring(user, now));
            return true;
        });

        return (_tokens.GenerateJwtToken(user), await _refreshTokens.IssueAsync(user.Id));
    }

    private async Task DeleteExpiredAsync(DateTimeOffset now)
    {
        try
        {
            await _users.DeleteWithDataAsync(DemoAccounts.EmailSuffix, now - DemoAccounts.Lifetime);
        }
        catch (Exception ex)
        {
            // Housekeeping (e.g. a visitor saved something mid-delete): the next demo tries again
            _logger.LogWarning(ex, "Expired demo accounts could not be deleted");
        }
    }
}
