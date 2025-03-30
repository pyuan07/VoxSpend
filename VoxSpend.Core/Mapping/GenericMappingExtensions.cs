using System.Collections.Generic;
using System.Linq;
using AutoMapper;

namespace VoxSpend.Core.Mapping
{
    /// <summary>
    /// Generic extension methods for mapping between different model types
    /// </summary>
    public static class GenericMappingExtensions
    {
        /// <summary>
        /// Maps a source object to a destination type
        /// </summary>
        /// <typeparam name="TSource">The source type</typeparam>
        /// <typeparam name="TDestination">The destination type</typeparam>
        /// <param name="source">The source object</param>
        /// <param name="mapper">The mapper instance</param>
        /// <returns>The mapped destination object</returns>
        public static TDestination MapTo<TSource, TDestination>(this TSource source, IMapper mapper)
            where TSource : class
            where TDestination : class
        {
            if (source == null) return null;
            return mapper.Map<TDestination>(source);
        }

        /// <summary>
        /// Maps a collection of source objects to destination type objects
        /// </summary>
        /// <typeparam name="TSource">The source type</typeparam>
        /// <typeparam name="TDestination">The destination type</typeparam>
        /// <param name="sources">The collection of source objects</param>
        /// <param name="mapper">The mapper instance</param>
        /// <returns>The collection of mapped destination objects</returns>
        public static IEnumerable<TDestination> MapCollectionTo<TSource, TDestination>(
            this IEnumerable<TSource> sources,
            IMapper mapper)
            where TSource : class
            where TDestination : class
        {
            if (sources == null) return Enumerable.Empty<TDestination>();
            return sources.Select(s => s.MapTo<TSource, TDestination>(mapper));
        }

        /// <summary>
        /// Updates an existing destination object with values from a source object
        /// </summary>
        /// <typeparam name="TSource">The source type</typeparam>
        /// <typeparam name="TDestination">The destination type</typeparam>
        /// <param name="destination">The destination object to update</param>
        /// <param name="source">The source object with updated values</param>
        /// <param name="mapper">The mapper instance</param>
        /// <returns>The updated destination object</returns>
        public static TDestination UpdateFrom<TSource, TDestination>(
            this TDestination destination,
            TSource source,
            IMapper mapper)
            where TSource : class
            where TDestination : class
        {
            if (source == null || destination == null) return destination;
            return mapper.Map(source, destination);
        }
    }
} 