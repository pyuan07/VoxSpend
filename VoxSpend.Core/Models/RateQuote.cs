namespace VoxSpend.Core.Models;

/// <summary>An exchange rate (units of the target currency per 1 unit of the source) and when it was fetched.</summary>
public sealed record RateQuote(decimal Rate, DateTimeOffset FetchedAt);
