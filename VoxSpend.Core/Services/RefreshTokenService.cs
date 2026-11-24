using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Constants;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Database-backed refresh tokens. Rows represent active sessions only:
    /// rotation and revocation delete the row, and a user's expired rows are pruned on each issue.
    /// </summary>
    public class RefreshTokenService : IRefreshTokenService
    {
        private readonly IRepository<RefreshToken> _repository;
        private readonly ITokenService _tokenService;
        private readonly TimeSpan _lifetime;

        public RefreshTokenService(
            IRepository<RefreshToken> repository,
            ITokenService tokenService,
            IConfiguration configuration)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));

            var days = configuration?.GetValue("JwtSettings:RefreshTokenExpirationDays", SecurityConstants.Cookies.RefreshTokenExpiryDays)
                       ?? SecurityConstants.Cookies.RefreshTokenExpiryDays;
            _lifetime = TimeSpan.FromDays(days);
        }

        public async Task<string> IssueAsync(Guid userId)
        {
            var now = DateTimeOffset.UtcNow;

            var expired = await _repository.FindAsync(t => t.UserId == userId && t.ExpiresAt <= now);
            foreach (var row in expired)
            {
                await _repository.DeleteAsync(row);
            }

            var rawToken = _tokenService.GenerateRefreshToken();
            await _repository.AddAsync(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = Hash(rawToken),
                CreatedAt = now,
                ExpiresAt = now.Add(_lifetime)
            });

            return rawToken;
        }

        public async Task<(Guid UserId, string NewRefreshToken)?> RotateAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return null;

            var hash = Hash(refreshToken);
            var existing = await _repository.FirstOrDefaultAsync(t => t.TokenHash == hash);
            if (existing == null)
                return null;

            try
            {
                await _repository.DeleteAsync(existing);
            }
            catch (DbUpdateConcurrencyException)
            {
                // A concurrent refresh (e.g. a second tab) consumed this token first.
                // Exactly one caller wins the rotation; the loser is treated as an invalid token.
                return null;
            }

            if (existing.ExpiresAt <= DateTimeOffset.UtcNow)
                return null;

            var newToken = await IssueAsync(existing.UserId);
            return (existing.UserId, newToken);
        }

        public async Task RevokeAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return;

            var hash = Hash(refreshToken);
            var existing = await _repository.FirstOrDefaultAsync(t => t.TokenHash == hash);
            if (existing != null)
            {
                await _repository.DeleteAsync(existing);
            }
        }

        public async Task RevokeAllForUserAsync(Guid userId)
        {
            var rows = await _repository.FindAsync(t => t.UserId == userId);
            foreach (var row in rows)
            {
                await _repository.DeleteAsync(row);
            }
        }

        internal static string Hash(string rawToken) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
    }
}
