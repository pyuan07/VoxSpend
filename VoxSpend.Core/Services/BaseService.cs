using VoxSpend.Core.Exceptions;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Base service class with common functionality
    /// </summary>
    /// <typeparam name="TEntity">Entity type</typeparam>
    /// <typeparam name="TDto">DTO type</typeparam>
    /// <typeparam name="TCreateDto">Create DTO type</typeparam>
    /// <typeparam name="TUpdateDto">Update DTO type</typeparam>
    public abstract class BaseService<TEntity, TDto, TCreateDto, TUpdateDto>
        where TEntity : class
    {
        protected readonly IRepository<TEntity> _repository;

        protected BaseService(IRepository<TEntity> repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        /// <summary>
        /// Build a new, unsaved entity from the create DTO
        /// </summary>
        protected abstract TEntity ToEntity(TCreateDto createDto);

        /// <summary>
        /// Copy the editable fields from the update DTO onto the existing entity
        /// </summary>
        protected abstract void ApplyUpdate(TUpdateDto updateDto, TEntity entity);

        /// <summary>
        /// Get entity by ID with user validation
        /// </summary>
        protected virtual async Task<TEntity?> GetEntityByIdAsync(int id, Guid userId)
        {
            var entity = await _repository.GetByIdAsync(id);
            return ValidateUserAccess(entity, userId) ? entity : null;
        }

        /// <summary>
        /// Validate that the entity belongs to the user
        /// </summary>
        protected abstract bool ValidateUserAccess(TEntity? entity, Guid userId);

        /// <summary>
        /// Set user ID on entity before creation
        /// </summary>
        protected abstract void SetUserId(TEntity entity, Guid userId);

        /// <summary>
        /// Common create entity logic
        /// </summary>
        protected virtual async Task<TEntity> CreateEntityAsync(TCreateDto createDto, Guid userId)
        {
            var entity = ToEntity(createDto);
            SetUserId(entity, userId);
            return await _repository.AddAsync(entity);
        }

        /// <summary>
        /// Common update entity logic
        /// </summary>
        protected virtual async Task<TEntity> UpdateEntityAsync(int id, TUpdateDto updateDto, Guid userId)
        {
            var existingEntity = await GetEntityByIdAsync(id, userId);
            if (existingEntity == null)
            {
                throw new EntityNotFoundException(typeof(TEntity), id);
            }

            ApplyUpdate(updateDto, existingEntity);
            await _repository.UpdateAsync(existingEntity);
            return existingEntity;
        }
    }
}