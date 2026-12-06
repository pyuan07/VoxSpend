using System;

namespace VoxSpend.Core.Exceptions
{
    /// <summary>
    /// Exception thrown when an entity is not found
    /// </summary>
    public class EntityNotFoundException : DomainException
    {
        /// <summary>
        /// Type of the entity that was not found
        /// </summary>
        public Type? EntityType { get; }
        
        /// <summary>
        /// ID of the entity that was not found
        /// </summary>
        public object? EntityId { get; }

        public EntityNotFoundException(Type entityType, object entityId) 
            : base($"Entity of type {entityType.Name} with id {entityId} was not found.", "ENTITY_NOT_FOUND")
        {
            EntityType = entityType;
            EntityId = entityId;
        }

        public EntityNotFoundException(string message) : base(message, "ENTITY_NOT_FOUND")
        {
        }

        public EntityNotFoundException(string message, Exception innerException) 
            : base(message, innerException, "ENTITY_NOT_FOUND")
        {
        }
    }
} 