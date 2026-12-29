using Microsoft.EntityFrameworkCore;
using Npgsql;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    public class UserService : IUserService
    {
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<Account> _accountRepository;
        private readonly IRepository<UserExternalLogin> _externalLoginRepository;

        public UserService(
            IRepository<User> userRepository,
            IRepository<Account> accountRepository,
            IRepository<UserExternalLogin> externalLoginRepository)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));
            _externalLoginRepository = externalLoginRepository ?? throw new ArgumentNullException(nameof(externalLoginRepository));
        }

        public async Task<User?> GetUserByIdAsync(Guid userId)
        {
            return await _userRepository.GetQueryable()
                .Include(u => u.ExternalLogins)
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            var normalizedEmail = email.ToLower();
            return await _userRepository.GetQueryable()
                .Include(u => u.ExternalLogins)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
        }

        private async Task<User?> GetUserByUsernameAsync(string username)
        {
            return await _userRepository.FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());
        }

        public async Task<bool> IsUsernameTakenAsync(string username)
            => await GetUserByUsernameAsync(username) != null;

        public async Task<User?> GetUserByExternalIdAsync(string externalId, string provider)
        {
            var login = await _externalLoginRepository.GetQueryable()
                .Include(l => l.User)
                .ThenInclude(u => u.ExternalLogins)
                .FirstOrDefaultAsync(l => l.ProviderUserId == externalId && l.Provider == provider);
            return login?.User;
        }

        public async Task LinkExternalLoginAsync(Guid userId, string provider, string providerUserId)
        {
            // A demo account is deleted within a day; an identity linked to it would lose its records
            if (await _userRepository.AnyAsync(u => u.Id == userId && u.Email.EndsWith(Demo.DemoAccounts.EmailSuffix)))
            {
                throw new InvalidOperationException($"A demo account can't be linked to {provider}. Sign in with {provider} instead to create your own account.");
            }

            var existingByProviderId = await _externalLoginRepository.FirstOrDefaultAsync(
                l => l.Provider == provider && l.ProviderUserId == providerUserId);
            if (existingByProviderId != null)
            {
                if (existingByProviderId.UserId != userId)
                {
                    throw new InvalidOperationException($"This {provider} account is already linked to another user");
                }
                return;
            }

            // Never silently swap a linked identity: the old one would stop signing in without warning.
            var existingForUserProvider = await _externalLoginRepository.FirstOrDefaultAsync(
                l => l.UserId == userId && l.Provider == provider);
            if (existingForUserProvider != null)
            {
                throw new InvalidOperationException($"A different {provider} account is already linked to this user");
            }

            try
            {
                await _externalLoginRepository.AddAsync(new UserExternalLogin
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Provider = provider,
                    ProviderUserId = providerUserId,
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // A concurrent request linked the same identity (or this provider) first; the unique
                // indexes on UserExternalLogins rejected this one.
                throw new InvalidOperationException($"This {provider} account is already linked", ex);
            }
        }

        public Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> operation)
            => _userRepository.ExecuteInTransactionAsync(operation);

        public async Task UnlinkAllExternalLoginsAsync(Guid userId)
        {
            var logins = await _externalLoginRepository.FindAsync(l => l.UserId == userId);
            foreach (var login in logins)
            {
                await _externalLoginRepository.DeleteAsync(login);
            }
        }

        public async Task<bool> UpdateUser(User user)
        {
            var userDb = await _userRepository.GetByIdAsync(user.Id);
            if (userDb == null)
            {
                throw new ArgumentException("User not found");
            }
            if (!userDb.Email.ToLower().Equals(user.Email.ToLower()))
            {
                throw new InvalidOperationException("User email cannot be changed");
            }

            await _userRepository.UpdateAsync(user);
            return true;
        }

        public async Task<bool> UpdateUserProfileAsync(Guid userId, CurrencyCode defaultCurrency, string defaultLanguage, string? voiceLanguage = null)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                throw new ArgumentException("User not found");
            }

            user.DefaultCurrency = defaultCurrency;
            user.DefaultLanguage = defaultLanguage;

            if (voiceLanguage != null)
            {
                if (string.Equals(voiceLanguage.Trim(), "auto", StringComparison.OrdinalIgnoreCase))
                    user.VoiceLanguage = null;
                else
                    user.VoiceLanguage = Voices.SpeechLanguages.Normalize(voiceLanguage)
                        ?? throw new ArgumentException($"Voice language '{voiceLanguage}' is not supported.");
            }

            await _userRepository.UpdateAsync(user);
            return true;
        }

        public async Task CompleteOnboardingAsync(Guid userId)
        {
            var user = await _userRepository.GetByIdAsync(userId)
                ?? throw new ArgumentException("User not found");

            if (user.OnboardingCompletedAt != null)
                return;

            user.OnboardingCompletedAt = DateTimeOffset.UtcNow;
            await _userRepository.UpdateAsync(user);
        }

        // The user row and its default account are saved separately; commit them together.
        public Task<User> CreateUserAsync(string email, string username, string passwordHash, CurrencyCode? defaultCurrency)
            => ExecuteInTransactionAsync(() => CreateUserCoreAsync(email, username, passwordHash, defaultCurrency));

        private async Task<User> CreateUserCoreAsync(string email, string username, string passwordHash, CurrencyCode? defaultCurrency)
        {
            var existingUser = await GetUserByEmailAsync(email);
            if (existingUser != null)
            {
                throw new InvalidOperationException("Email is already registered");
            }

            var existingUsername = await GetUserByUsernameAsync(username);
            if (existingUsername != null)
            {
                throw new InvalidOperationException("Username is already taken");
            }

            var userCurrency = defaultCurrency ?? CurrencyCode.USD;

            // Create new user
            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                Username = username,
                PasswordHash = passwordHash,
                DefaultCurrency = userCurrency,
                CreatedAt = DateTimeOffset.UtcNow,
                IsEmailVerified = false // Require email verification by default
            };

            await _userRepository.AddAsync(user);

            // Create a default account for the user
            var defaultAccount = new Account
            {
                Name = "Default Account",
                Description = "Your default spending account",
                Type = AccountType.Checking,
                Balance = 0,
                Currency = userCurrency,
                Icon = "wallet",
                Color = "#6366f1",
                IsDefault = true,
                IsActive = true,
                UserId = user.Id,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await _accountRepository.AddAsync(defaultAccount);

            return user;
        }
    }
}
