using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Interfaces.Repositories
{
    public interface ICategoryRepository : IRepository<Category>
    {
        /// <summary>True when any transaction or recurring transaction still references the category.</summary>
        Task<bool> IsInUseAsync(int categoryId);
    }
}
