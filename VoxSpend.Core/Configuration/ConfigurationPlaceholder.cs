namespace VoxSpend.Core.Configuration;

/// <summary>
/// Rejects unset values and unexpanded configuration placeholders (e.g. <c>PLACEHOLDER_*</c> or <c>${ENV_VAR}</c>).
/// </summary>
public static class ConfigurationPlaceholder
{
    public static bool IsUsable(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && !value.TrimStart().StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase)
        && !value.Contains("${", StringComparison.Ordinal);

    public static string? UsableOrNull(string? value) =>
        IsUsable(value) ? value!.Trim() : null;
}
