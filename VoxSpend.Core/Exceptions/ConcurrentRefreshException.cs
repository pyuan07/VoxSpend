namespace VoxSpend.Core.Exceptions;

/// <summary>Thrown when a concurrent refresh request already rotated the replacement token.</summary>
public sealed class ConcurrentRefreshException : DomainException
{
    public ConcurrentRefreshException(string message)
        : base(message, "CONCURRENT_REFRESH")
    {
    }
}
