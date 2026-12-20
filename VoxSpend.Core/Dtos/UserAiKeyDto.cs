namespace VoxSpend.Core.DTOs
{
    /// <summary>A saved user API key as the client sees it: never the key itself, only its last characters.</summary>
    public sealed record UserAiKeyDto(
        string Provider,
        string KeyHint,
        string? ModelName,
        string EffectiveModel,
        bool IsDefault,
        DateTimeOffset UpdatedAt);

    /// <summary>
    /// What the AI settings screen needs: the user's keys, whether the built-in AI is available and, when it is
    /// limited, how many of today's requests on it (UTC day) the user has made. <c>DailyLimit</c> null = no limit.
    /// </summary>
    public sealed record UserAiSettingsDto(
        bool UserKeysEnabled,
        bool ServerAiAvailable,
        IReadOnlyList<UserAiProviderDto> Providers,
        IReadOnlyList<UserAiKeyDto> Keys,
        int? DailyLimit = null,
        int UsedToday = 0);

    /// <summary>A provider a user can add a key for, and the model used when they don't name one.</summary>
    public sealed record UserAiProviderDto(string Name, string DefaultModel);

    public sealed record SaveUserAiKeyDto(string? ApiKey, string? ModelName, bool MakeDefault = true);
}
