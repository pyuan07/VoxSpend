using AutoMapper;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Mapping;

namespace VoxSpend.WebApi.Models.Common
{
    public class PagedResponse<TResponse> 
    {
        public IEnumerable<TResponse> Items { get; set; }

        public PaginationMetadata Pagination { get; set; }
    }

    /// <summary>
    /// Pagination metadata
    /// </summary>
    public class PaginationMetadata
    {
        /// <summary>
        /// The current page number (1-based)
        /// </summary>
        public int CurrentPage { get; set; }

        /// <summary>
        /// The total number of pages
        /// </summary>
        public int TotalPages { get; set; }

        /// <summary>
        /// The page size
        /// </summary>
        public int PageSize { get; set; }

        /// <summary>
        /// The total count of items across all pages
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// Whether there is a previous page
        /// </summary>
        public bool HasPrevious => CurrentPage > 1;

        /// <summary>
        /// Whether there is a next page
        /// </summary>
        public bool HasNext => CurrentPage < TotalPages;
    }

    public static class PaginationResponseExtensions
    {
        public static PagedResponse<TResponse> ToPagedResponse<TDto, TResponse>(
            this PagedResult<TDto> pagedResult, IMapper mapper)
            where TDto : class
            where TResponse : class
        {
            if (pagedResult == null)
            {
                return new PagedResponse<TResponse>
                {
                    Items = new List<TResponse>(),
                    Pagination = new PaginationMetadata()
                };
            }

            return new PagedResponse<TResponse>
            {
                Items = pagedResult.Items.MapCollectionTo<TDto, TResponse>(mapper),
                Pagination = new PaginationMetadata
                {
                    CurrentPage = pagedResult.Pagination.Page,
                    TotalPages = pagedResult.Pagination.TotalPages,
                    PageSize = pagedResult.Pagination.PageSize,
                    TotalCount = pagedResult.Pagination.TotalCount
                }
            };
        }
    }
}
