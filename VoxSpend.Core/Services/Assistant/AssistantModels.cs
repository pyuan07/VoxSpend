using System.Text.Json;

namespace VoxSpend.Core.Services.Assistant
{
    /// <summary>What <c>POST /api/assistant/ask</c> returns: the model's answer plus the data it was based on.</summary>
    public sealed record AssistantAnswer(string Answer, AssistantTable? Data = null, AssistantChart? Chart = null);

    /// <summary>How the client should format a column. Labels are translated on the client from <see cref="AssistantColumn.Key"/>.</summary>
    public static class AssistantColumnKind
    {
        public const string Text = "text";
        public const string Money = "money";
        public const string Number = "number";
        public const string Date = "date";
        public const string Percent = "percent";
    }

    public sealed record AssistantColumn(string Key, string Kind);

    /// <summary>
    /// The result of one tool call. The same object is shown to the model (as data) and returned to the client.
    /// Money columns are in <see cref="Currency"/>, the user's default currency.
    /// </summary>
    public sealed record AssistantTable(
        string Tool,
        string Currency,
        IReadOnlyList<AssistantColumn> Columns,
        IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows)
    {
        /// <summary>Extra figures the model should not have to compute itself (e.g. the change between two periods).</summary>
        public IReadOnlyDictionary<string, decimal>? Summary { get; init; }

        /// <summary>Set by tools whose rows make sense as a bar chart (label → amount).</summary>
        public AssistantChart? SuggestedChart { get; init; }
    }

    public sealed record AssistantChart(string Type, string LabelKey, string ValueKey)
    {
        public const string Bar = "bar";
    }

    /// <summary>
    /// One reply from the model, in the strict JSON protocol described in <see cref="AssistantPrompt"/>:
    /// either <c>{"tool": "...", "args": {...}}</c> or <c>{"answer": "...", "chart": "bar" | "none"}</c>.
    /// </summary>
    public sealed class AssistantModelReply
    {
        public string? Tool { get; set; }
        public JsonElement? Args { get; set; }
        public string? Answer { get; set; }
        public string? Chart { get; set; }

        public bool IsToolRequest => !string.IsNullOrWhiteSpace(Tool) && string.IsNullOrWhiteSpace(Answer);
        public bool IsAnswer => !string.IsNullOrWhiteSpace(Answer) && string.IsNullOrWhiteSpace(Tool);
    }

    /// <summary>Limits for one question. Bound from the <c>Assistant</c> configuration section.</summary>
    public sealed record AssistantOptions
    {
        public int MaxToolCalls { get; init; } = 4;
        public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(45);
        public int MaxQuestionLength { get; init; } = 500;
    }
}
