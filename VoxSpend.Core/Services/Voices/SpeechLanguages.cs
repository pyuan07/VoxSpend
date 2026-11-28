using System;
using System.Collections.Generic;

namespace VoxSpend.Core.Services.Voices
{
    /// <summary>
    /// The app's speech language codes ("en", "cn", "tw", ...) and the locales they stand for.
    /// Voice requests may also send a locale ("zh-TW") or a script tag ("zh-Hant"); <see cref="Normalize"/>
    /// turns any of these into the app code, so every provider agrees on what a code means.
    /// </summary>
    public static class SpeechLanguages
    {
        public const string English = "en";
        public const string ChineseSimplified = "cn";
        public const string ChineseTraditional = "tw";

        private static readonly Dictionary<string, string> Locales = new(StringComparer.OrdinalIgnoreCase)
        {
            [English] = "en-US",
            [ChineseSimplified] = "zh-CN",
            [ChineseTraditional] = "zh-TW",
            ["fr"] = "fr-FR",
            ["de"] = "de-DE",
            ["es"] = "es-ES",
        };

        private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["zh"] = ChineseSimplified,
            ["zh-Hans"] = ChineseSimplified,
            ["zh-SG"] = ChineseSimplified,
            ["zh-Hant"] = ChineseTraditional,
            ["zh-Hant-TW"] = ChineseTraditional,
        };

        /// <summary>
        /// Returns the app code for <paramref name="code"/> (case-insensitive; accepts "cn", "zh-CN", "zh-TW", "zh-Hant", "en-US", ...),
        /// or null when it is empty, "auto" or not supported.
        /// </summary>
        public static string? Normalize(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            code = code.Trim().Replace('_', '-');

            if (Locales.ContainsKey(code))
                return code.ToLowerInvariant();

            if (Aliases.TryGetValue(code, out var alias))
                return alias;

            foreach (var (appCode, locale) in Locales)
            {
                if (string.Equals(locale, code, StringComparison.OrdinalIgnoreCase))
                    return appCode;
            }

            return null;
        }

        /// <summary>The BCP-47 locale for an app code from <see cref="Normalize"/> (e.g. "tw" → "zh-TW").</summary>
        public static string ToLocale(string appCode) =>
            Locales.TryGetValue(appCode, out var locale)
                ? locale
                : throw new ArgumentException($"Unsupported speech language '{appCode}'.", nameof(appCode));

        /// <summary>
        /// The language to transcribe in: the requested one when it is supported, otherwise
        /// <paramref name="configuredDefault"/> (VoiceSettings:DefaultLanguage), otherwise English.
        /// </summary>
        public static string Resolve(string? requested, string? configuredDefault) =>
            Normalize(requested) ?? Normalize(configuredDefault) ?? English;
    }
}
