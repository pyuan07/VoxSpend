using AutoMapper;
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
        protected readonly IMapper _mapper;

        protected BaseService(IRepository<TEntity> repository, IMapper mapper)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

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
            var entity = _mapper.Map<TEntity>(createDto);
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
                throw new UnauthorizedAccessException("Entity not found or access denied.");
            }

            _mapper.Map(updateDto, existingEntity);
            await _repository.UpdateAsync(existingEntity);
            return existingEntity;
        }
    }
}