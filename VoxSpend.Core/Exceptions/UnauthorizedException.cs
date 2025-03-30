using System;

namespace VoxSpend.Core.Exceptions
{
    /// <summary>
    /// Exception thrown when a user attempts an unauthorized operation
    /// </summary>
    public class UnauthorizedException : DomainException
    {
        public UnauthorizedException(string message = "You are not authorized to perform this operation.") 
            : base(message, "UNAUTHORIZED")
        {
        }

        public UnauthorizedException(string message, Exception innerException) 
            : base(message, innerException, "UNAUTHORIZED")
        {
        }
    }
} 