using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    public class UserAiCredentialRepository : IUserAiCredentialRepository
    {
        private readonly AppDbContext _dbContext;

        public UserAiCredentialRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public Task<List<UserAiCredential>> GetForUserAsync(Guid userId) =>
            _dbContext.UserAiCredentials
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.Provider)
                .ToListAsync();

        public async Task<UserAiCredential> UpsertAsync(UserAiCredential credential, bool makeDefault)
        {
            var now = DateTimeOffset.UtcNow;
            var all = await _dbContext.UserAiCredentials
                .Where(c => c.UserId == credential.UserId)
                .ToListAsync();

            var existing = all.FirstOrDefault(c => c.Provider == credential.Provider);
            if (existing == null)
            {
                credential.Id = credential.Id == Guid.Empty ? Guid.NewGuid() : credential.Id;
                credential.CreatedAt = now;
                credential.UpdatedAt = now;
                _dbContext.UserAiCredentials.Add(credential);
                all.Add(credential);
                existing = credential;
            }
            else
            {
                existing.EncryptedApiKey = credential.EncryptedApiKey;
                existing.KeyHint = credential.KeyHint;
                existing.ModelName = credential.ModelName;
                existing.UpdatedAt = now;
            }

            // The first key a user saves is their default even when not asked
            if (makeDefault || all.All(c => !c.IsDefault || c == existing))
            {
                foreach (var other in all)
                    other.IsDefault = other == existing;
            }

            await _dbContext.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(Guid userId, string provider)
        {
            var all = await _dbContext.UserAiCredentials.Where(c => c.UserId == userId).ToListAsync();
            var target = all.FirstOrDefault(c => c.Provider == provider);
            if (target == null)
                return false;

            _dbContext.UserAiCredentials.Remove(target);

            // Keep a default while the user still has keys
            if (target.IsDefault)
            {
                var next = all.Where(c => c != target).OrderByDescending(c => c.UpdatedAt).FirstOrDefault();
                if (next != null)
                    next.IsDefault = true;
            }

            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetDefaultAsync(Guid userId, string provider)
        {
            var all = await _dbContext.UserAiCredentials.Where(c => c.UserId == userId).ToListAsync();
            if (all.All(c => c.Provider != provider))
                return false;

            foreach (var c in all)
                c.IsDefault = c.Provider == provider;

            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
