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

    /// <summary>What the AI settings screen needs: the user's keys and whether the built-in AI is available.</summary>
    public sealed record UserAiSettingsDto(
        bool UserKeysEnabled,
        bool ServerAiAvailable,
        IReadOnlyList<UserAiProviderDto> Providers,
        IReadOnlyList<UserAiKeyDto> Keys);

    /// <summary>A provider a user can add a key for, and the model used when they don't name one.</summary>
    public sealed record UserAiProviderDto(string Name, string DefaultModel);

    public sealed record SaveUserAiKeyDto(string? ApiKey, string? ModelName, bool MakeDefault = true);
}
