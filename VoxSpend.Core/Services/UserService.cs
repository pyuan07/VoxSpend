using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    public class UserService : IUserService
    {
        private readonly IRepository<User> _userRepository;
        private readonly IConfiguration _configuration;
        private readonly IRepository<Account> _accountRepository;

        public UserService(IRepository<User> userRepository, IConfiguration configuration, IRepository<Account> accountRepository)
        {
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));
        }

        public async Task<User> GetUserByIdAsync(Guid userId)
        {
            return await _userRepository.GetByIdAsync(userId);
        }

        public async Task<User> GetUserByEmailAsync(string email)
        {
            return await _userRepository.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<User> GetUserByUsernameAsync(string username)
        {
            return await _userRepository.FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());
        }

        public async Task<User> GetUserByExternalIdAsync(string externalId, string provider)
        {
            return await _userRepository.FirstOrDefaultAsync(u => 
                u.ExternalId == externalId && 
                u.ExternalProvider == provider);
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

        public async Task<bool> UpdateUserProfileAsync(Guid userId, CurrencyCode defaultCurrency, string defaultLanguage)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                throw new ArgumentException("User not found");
            }

            user.DefaultCurrency = defaultCurrency;
            user.DefaultLanguage = defaultLanguage;

            await _userRepository.UpdateAsync(user);
            return true;
        }

        public async Task<User> CreateUserAsync(string email, string username, string passwordHash, CurrencyCode? defaultCurrency)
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
