using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Interfaces.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        /// <summary>
        /// Permanently deletes the users whose email ends with <paramref name="emailSuffix"/> and who were created
        /// before <paramref name="createdBefore"/>, with everything they own. Returns how many users were deleted.
        /// </summary>
        Task<int> DeleteWithDataAsync(string emailSuffix, DateTimeOffset createdBefore);
    }
}
