using System;
using System.Collections.Generic;

namespace VoxSpend.Core.Exceptions
{
    /// <summary>
    /// Exception thrown when validation fails
    /// </summary>
    public class ValidationException : DomainException
    {
        /// <summary>
        /// List of validation errors
        /// </summary>
        public IReadOnlyList<string> ValidationErrors { get; }

        public ValidationException(string message, IEnumerable<string>? validationErrors = null) 
            : base(message, "VALIDATION_FAILED")
        {
            ValidationErrors = validationErrors != null 
                ? new List<string>(validationErrors) 
                : new List<string>();
        }

        public ValidationException(string message, Exception innerException, IEnumerable<string>? validationErrors = null) 
            : base(message, innerException, "VALIDATION_FAILED")
        {
            ValidationErrors = validationErrors != null 
                ? new List<string>(validationErrors) 
                : new List<string>();
        }
    }
} 