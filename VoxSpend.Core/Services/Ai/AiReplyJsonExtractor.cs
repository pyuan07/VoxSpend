using System.Buffers;
using System.Text.Json;
using System.Text.RegularExpressions;
using NLog;

namespace VoxSpend.Core.Services.Ai;

/// <summary>Cleans markdown fences / reasoning blocks and extracts typed JSON payloads from model replies.</summary>
internal static class AiReplyJsonExtractor
{
    private static readonly SearchValues<char> JsonOpeners = SearchValues.Create("{[");

    private static readonly Regex ThinkBlockPattern = new(
        @"<think>.*?</think>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(200));

    private static readonly JsonSerializerOptions ReplyJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        // Models sometimes quote numbers ("12.50")
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
    };

    public static T? Deserialize<T>(string reply, ILogger logger, string providerName, string modelName)
    {
        if (typeof(T) == typeof(string))
            return (T)(object)(reply?.Trim() ?? string.Empty);

        var sanitized = StripThinkingAndFences(reply);
        var primary = CleanJsonContent(reply);

        try
        {
            return JsonSerializer.Deserialize<T>(primary, ReplyJsonOptions);
        }
        catch (JsonException primaryEx)
        {
            if (TryDeserializeBalancedCandidate<T>(sanitized, out var recovered))
                return recovered;

            logger.Error(primaryEx, "{Provider}/{Model} reply is not valid JSON ({Length} chars)",
                providerName, modelName, primary.Length);
            return default;
        }
    }

    public static string CleanJsonContent(string jsonContent)
    {
        jsonContent = StripThinkingAndFences(jsonContent);
        if (jsonContent.Length == 0)
            return string.Empty;

        if (IsValidJson(jsonContent))
            return jsonContent;

        // Scan for the first balanced JSON object or array that parses cleanly, skipping prose brackets.
        for (var start = 0; start < jsonContent.Length; start++)
        {
            var open = jsonContent[start];
            if (open is not ('{' or '['))
                continue;

            if (TryExtractBalancedJson(jsonContent, start, out var endIndex))
            {
                var candidate = jsonContent[start..(endIndex + 1)];
                if (IsValidJson(candidate))
                    return candidate;
            }
        }

        return jsonContent;
    }

    private static bool TryDeserializeBalancedCandidate<T>(string content, out T? result)
    {
        for (var start = 0; start < content.Length; start++)
        {
            var open = content[start];
            if (open is not ('{' or '['))
                continue;

            if (!TryExtractBalancedJson(content, start, out var endIndex))
                continue;

            var candidate = content[start..(endIndex + 1)];
            try
            {
                var deserialized = JsonSerializer.Deserialize<T>(candidate, ReplyJsonOptions);
                if (deserialized is not null)
                {
                    result = deserialized;
                    return true;
                }
            }
            catch (JsonException)
            {
                // Skip non-matching balanced JSON fragments (e.g. prose footnotes like [1])
            }
        }

        result = default;
        return false;
    }

    private static string StripThinkingAndFences(string jsonContent)
    {
        if (string.IsNullOrWhiteSpace(jsonContent))
            return string.Empty;

        jsonContent = ThinkBlockPattern.Replace(jsonContent, string.Empty).Trim();

        // Models often wrap JSON in a markdown fence (```json or ```JSON)
        if (jsonContent.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            jsonContent = jsonContent.Substring(7);
        }
        else if (jsonContent.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = jsonContent.IndexOf('\n');
            var firstBrace = jsonContent.AsSpan().IndexOfAny(JsonOpeners);
            jsonContent = firstNewline >= 0 && (firstBrace < 0 || firstNewline < firstBrace)
                ? jsonContent[(firstNewline + 1)..]
                : jsonContent[3..];
        }

        if (jsonContent.EndsWith("```", StringComparison.Ordinal))
            jsonContent = jsonContent[..^3];

        return jsonContent.Trim();
    }

    private static bool TryExtractBalancedJson(string text, int start, out int endIndex)
    {
        var open = text[start];
        var close = open == '{' ? '}' : ']';
        var depth = 0;
        var strings = new JsonStringTracker();

        for (var i = start; i < text.Length; i++)
        {
            var c = text[i];
            if (strings.IsInsideString(c))
                continue;

            if (c == open)
            {
                depth++;
            }
            else if (c == close && --depth == 0)
            {
                endIndex = i;
                return true;
            }
        }

        endIndex = -1;
        return false;
    }

    private static bool IsValidJson(string candidate)
    {
        try
        {
            using var _ = JsonDocument.Parse(candidate);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Fed one character at a time; says whether it belongs to a JSON string literal (quotes and escapes
    /// included), so brackets inside strings are not counted.
    /// </summary>
    private sealed class JsonStringTracker
    {
        private bool _inString;
        private bool _escaped;

        public bool IsInsideString(char c)
        {
            if (!_inString)
            {
                _inString = c == '"';
                return _inString;
            }

            if (_escaped)
                _escaped = false;
            else if (c == '\\')
                _escaped = true;
            else if (c == '"')
                _inString = false;
            return true;
        }
    }
}
