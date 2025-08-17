using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Interfaces
{
    public interface IUserService
    {
        Task<User> GetUserByIdAsync(Guid userId);
        Task<User> GetUserByEmailAsync(string email);
        Task<User> GetUserByUsernameAsync(string username);
        Task<User> GetUserByExternalIdAsync(string externalId, string provider);
        Task<User> CreateUserAsync(string email, string username, string passwordHash, CurrencyCode? defaultCurrency);
        Task<bool> UpdateUserProfileAsync(Guid userId, CurrencyCode defaultCurrency, string defaultLanguage);
        Task<bool> UpdateUser(User user);
    }
}
