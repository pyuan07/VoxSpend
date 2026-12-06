using System;

namespace VoxSpend.Core.Exceptions
{
    /// <summary>
    /// Base exception for all domain-related exceptions
    /// </summary>
    public abstract class DomainException : Exception
    {
        /// <summary>
        /// Error code that can be used for client-side error handling
        /// </summary>
        public string? ErrorCode { get; }

        protected DomainException(string message, string? errorCode = null) : base(message)
        {
            ErrorCode = errorCode;
        }

        protected DomainException(string message, Exception innerException, string? errorCode = null) 
            : base(message, innerException)
        {
            ErrorCode = errorCode;
        }
    }
} 