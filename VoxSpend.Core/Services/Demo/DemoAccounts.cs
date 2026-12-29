namespace VoxSpend.Core.Services.Demo;

/// <summary>
/// Settings of the public "Try the demo" button (section <c>Demo</c>).
/// </summary>
public sealed class DemoOptions
{
    public const string SectionName = "Demo";

    public bool Enabled { get; set; }

    /// <summary>
    /// Demo accounts that may exist at once. With <c>AiSettings:DailyServerRequestLimit</c> this bounds what
    /// demo visitors can spend on the server's AI key in a day.
    /// </summary>
    public int MaxActiveAccounts { get; set; } = 100;
}

/// <summary>
/// Demo accounts are ordinary users recognised by their email domain, so they need no column of their own.
/// The domain ends in <c>.invalid</c>, which is reserved (RFC 2606): no mailbox can exist there.
/// </summary>
public static class DemoAccounts
{
    public const string EmailSuffix = "@demo.voxspend.invalid";

    /// <summary>A demo account older than this is deleted when the next demo starts.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public static bool IsDemo(string? email) =>
        email != null && email.EndsWith(EmailSuffix, StringComparison.OrdinalIgnoreCase);
}
