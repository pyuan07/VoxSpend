using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VoxSpend.WebApi.Models.Common
{
    /// <summary>
    /// Standard API response wrapper for all endpoints
    /// </summary>
    public class ApiResponse
    {
        /// <summary>
        /// Indicates whether the operation was successful
        /// </summary>
        public bool Success { get; set; }
        
        /// <summary>
        /// A message describing the result of the operation
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Message { get; set; }
        
        /// <summary>
        /// Error code in case of failure
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string ErrorCode { get; set; }

        /// <summary>
        /// Field-level validation errors, when the failure was a validation failure
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<string>? ValidationErrors { get; set; }
        
        /// <summary>
        /// Timestamp when the response was generated
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        
        
        
        /// <summary>
        /// Creates a successful response without data
        /// </summary>
        public static ApiResponse IsSuccess(string message)
        {
            return new ApiResponse
            {
                Success = true,
                Message = message
            };
        }
        
        /// <summary>
        /// Creates an error response
        /// </summary>
        public static ApiResponse IsError(string message, string? errorCode = null, IEnumerable<string>? validationErrors = null)
        {
            return new ApiResponse
            {
                Success = false,
                Message = message,
                ErrorCode = errorCode,
                ValidationErrors = validationErrors?.ToList()
            };
        }
    }

    /// <summary>
	/// API response with generic data
	/// </summary>
    /// <typeparam name="T">Type of data being returned</typeparam>
	public class ApiResponse<T> : ApiResponse
    {
        /// <summary>
        /// The main data payload
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public T Data { get; set; }


        /// <summary>
        /// Creates a successful response with data
        /// </summary>
        public static ApiResponse<T> IsSuccess(T data, string message = null)
        {
            return new ApiResponse<T>
            {
                Success = true,
                Data = data,
                Message = message
            };
        }
    }
} 