using System;
using AutoMapper;

namespace VoxSpend.WebApi.Mapping
{
    /// <summary>
    /// Base mapping profile for API-related mappings
    /// </summary>
    public abstract class BaseMappingProfile : Profile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BaseMappingProfile"/> class.
        /// </summary>
        protected BaseMappingProfile()
        {
            // Common configurations can be added here
        }
        
        /// <summary>
        /// Sets current timestamp for a destination field
        /// </summary>
        /// <typeparam name="TSource">The source type</typeparam>
        /// <typeparam name="TDestination">The destination type</typeparam>
        /// <param name="expression">The mapping expression</param>
        /// <param name="destinationMember">Expression to select the destination member</param>
        /// <returns>The mapping expression with timestamp set</returns>
        protected IMappingExpression<TSource, TDestination> SetCurrentTimestamp<TSource, TDestination>(
            IMappingExpression<TSource, TDestination> expression,
            System.Linq.Expressions.Expression<Func<TDestination, object>> destinationMember)
        {
            return expression.ForMember(
                destinationMember,
                opt => opt.MapFrom(src => DateTimeOffset.UtcNow));
        }
    }
} 