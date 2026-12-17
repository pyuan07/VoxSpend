using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Constants;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Database-backed refresh tokens with rotation and reuse detection.
    /// Only SHA-256 hashes of tokens are stored.
    /// </summary>
    public class RefreshTokenService : IRefreshTokenService
    {
        private const string InvalidTokenMessage = "Invalid or expired refresh token";
        private const int MaxReplacementChainHops = 16;

        /// <summary>
        /// How long after a rotation the old token may still be presented when its replacement was never used.
        /// A refresh whose response never reached the browser (the page was reloaded or closed mid-request) leaves
        /// the browser holding the old cookie; without this window its next refresh would look like theft and sign
        /// the user out everywhere.
        /// </summary>
        public static readonly TimeSpan RotationGracePeriod = TimeSpan.FromSeconds(30);

        private readonly IRefreshTokenRepository _repository;
        private readonly ITokenService _tokenService;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<RefreshTokenService> _logger;
        private readonly TimeSpan _tokenLifetime;

        public RefreshTokenService(
            IRefreshTokenRepository repository,
            ITokenService tokenService,
            TimeProvider timeProvider,
            ILogger<RefreshTokenService> logger,
            IConfiguration? configuration = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
            _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            var configuredDays = configuration?.GetValue<int?>("JwtSettings:RefreshTokenExpirationDays");
            var days = configuredDays is >= 1 ? configuredDays.Value : SecurityConstants.Cookies.RefreshTokenExpiryDays;
            _tokenLifetime = TimeSpan.FromDays(days);
        }

        public async Task<string> IssueAsync(Guid userId)
        {
            var now = _timeProvider.GetUtcNow();
            await _repository.DeleteExpiredForUserAsync(userId, now);

            var (rawToken, entity) = CreateToken(userId, now);
            await _repository.AddAsync(entity);
            return rawToken;
        }

        public async Task<(Guid UserId, string RefreshToken)> RotateAsync(string refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken))
            {
                throw new UnauthorizedAccessException(InvalidTokenMessage);
            }

            var current = await _repository.GetByHashAsync(HashToken(refreshToken))
                ?? throw new UnauthorizedAccessException(InvalidTokenMessage);

            var now = _timeProvider.GetUtcNow();

            if (current.RevokedAt != null)
            {
                var retry = await TryRotateLostReplacementAsync(current, now);
                if (retry != null)
                {
                    return (current.UserId, retry);
                }

                // A revoked token should never be presented again: assume it was stolen.
                var revoked = await _repository.RevokeAllForUserAsync(current.UserId, now);
                _logger.LogWarning(
                    "Revoked refresh token reused for user {UserId}; revoked {Count} active token(s)",
                    current.UserId, revoked);
                throw new UnauthorizedAccessException(InvalidTokenMessage);
            }

            if (current.ExpiresAt <= now)
            {
                throw new UnauthorizedAccessException(InvalidTokenMessage);
            }

            var (rawToken, replacement) = CreateToken(current.UserId, now);
            if (!await _repository.TryRotateAsync(current, replacement))
            {
                // Lost a race with a concurrent refresh of the same token.
                throw new UnauthorizedAccessException(InvalidTokenMessage);
            }

            await _repository.DeleteExpiredForUserAsync(current.UserId, now);
            return (current.UserId, rawToken);
        }

        /// <summary>
        /// The old token of a rotation that happened moments ago, whose replacement has not been used: the client
        /// most likely never received the replacement. Rotate the unused replacement instead (revoking it) and hand
        /// the new token to this caller. Returns null when this is not that case, which the caller treats as reuse.
        /// </summary>
        private async Task<string?> TryRotateLostReplacementAsync(RefreshToken current, DateTimeOffset now)
        {
            if (current.ReplacedByTokenHash == null || now - current.RevokedAt > RotationGracePeriod)
            {
                return null;
            }

            var replacement = await _repository.GetByHashAsync(current.ReplacedByTokenHash);
            if (replacement == null || replacement.RevokedAt != null || replacement.ExpiresAt <= now)
            {
                return null;
            }

            var (rawToken, next) = CreateToken(current.UserId, now);
            if (!await _repository.TryRotateAsync(replacement, next))
            {
                // The replacement was used at the same moment: this request lost the race, it is not theft.
                throw new ConcurrentRefreshException("Refresh token was concurrently rotated.");
            }

            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Refresh token for user {UserId} re-rotated after a lost response", current.UserId);
            return rawToken;
        }

        public async Task RevokeAsync(string refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken))
            {
                return;
            }

            var now = _timeProvider.GetUtcNow();
            var token = await _repository.GetByHashAsync(HashToken(refreshToken));
            if (token == null)
            {
                return;
            }

            if (token.RevokedAt == null)
            {
                await _repository.TryRevokeAsync(token, now);
                return;
            }

            // If a grace-period rotation occurred right before logout, follow the replacement chain
            // and revoke any active descendant so it cannot outlive the user's sign-out.
            var visited = new HashSet<string>(StringComparer.Ordinal) { token.TokenHash };
            var nextHash = token.ReplacedByTokenHash;
            for (var hop = 0; hop < MaxReplacementChainHops && !string.IsNullOrEmpty(nextHash); hop++)
            {
                if (!visited.Add(nextHash))
                {
                    break;
                }

                var descendant = await _repository.GetByHashAsync(nextHash);
                if (descendant == null)
                {
                    break;
                }

                if (descendant.RevokedAt == null)
                {
                    await _repository.TryRevokeAsync(descendant, now);
                    break;
                }

                nextHash = descendant.ReplacedByTokenHash;
            }
        }

        public async Task RevokeAllForUserAsync(Guid userId)
        {
            await _repository.RevokeAllForUserAsync(userId, _timeProvider.GetUtcNow());
        }

        // Lowercase hex: rows written before rotation tracking was added use this format.
        public static string HashToken(string rawToken)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private (string RawToken, RefreshToken Entity) CreateToken(Guid userId, DateTimeOffset now)
        {
            var rawToken = _tokenService.GenerateRefreshToken();
            var entity = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = HashToken(rawToken),
                CreatedAt = now,
                ExpiresAt = now.Add(_tokenLifetime)
            };
            return (rawToken, entity);
        }
    }
}
