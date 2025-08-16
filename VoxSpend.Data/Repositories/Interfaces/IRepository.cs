using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>
    /// Generic repository interface for basic CRUD operations
    /// </summary>
    /// <typeparam name="T">Entity type</typeparam>
    public interface IRepository<T> where T : class
    {
        /// <summary>
        /// Get entity by ID
        /// </summary>
        Task<T?> GetByIdAsync(object id);
        
        /// <summary>
        /// Get all entities
        /// </summary>
        Task<IReadOnlyList<T>> GetAllAsync();
        
        /// <summary>
        /// Find entities by predicate
        /// </summary>
        Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate);
        
        /// <summary>
        /// Add a new entity
        /// </summary>
        Task<T> AddAsync(T entity);

        /// <summary>
        /// Add multiple entities in a single operation
        /// </summary> 
        Task<IEnumerable<T>> AddRangeAsync(IEnumerable<T> entities);
        
        /// <summary>
        /// Update an existing entity
        /// </summary>
        Task UpdateAsync(T entity);
        
        /// <summary>
        /// Delete an entity
        /// </summary>
        Task DeleteAsync(T entity);
        
        /// <summary>
        /// Count entities by predicate
        /// </summary>
        Task<int> CountAsync(Expression<Func<T, bool>> predicate = null);
        
        /// <summary>
        /// Get first entity matching the predicate or null
        /// </summary>
        Task<T> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);
        
        /// <summary>
        /// Check if any entity matches the predicate
        /// </summary>
        Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);
        
        /// <summary>
        /// Get IQueryable to enable building complex queries with filtering, ordering, etc.
        /// </summary>
        /// <returns>IQueryable of entities</returns>
        IQueryable<T> GetQueryable();

        /// <summary>
        /// Get entities by user ID (for entities that have UserId property)
        /// </summary>
        Task<IEnumerable<T>> GetByUserIdAsync(Guid userId);

        /// <summary>
        /// Begin a database transaction
        /// </summary>
        Task<IDbContextTransaction> BeginTransactionAsync();

        /// <summary>
        /// Execute operation within a transaction using execution strategy (for retry strategies)
        /// </summary>
        Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> operation);
    }

    /// <summary>
    /// Alias for IRepository to match naming conventions
    /// </summary>
    public interface IGenericRepository<T> : IRepository<T> where T : class
    {
    }
} 