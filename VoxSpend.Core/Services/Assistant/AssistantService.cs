using System.Text.Json;
using NLog;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.Core.Services.Assistant
{
    /// <summary>
    /// Runs the tool loop for one question: ask the model, run the tool it requests (validated, scoped to the
    /// signed-in user), feed the result back as data, repeat until it answers. Bounded by
    /// <see cref="AssistantOptions.MaxToolCalls"/> and <see cref="AssistantOptions.Timeout"/>.
    /// </summary>
    public class AssistantService : IAssistantService
    {
        private const float Temperature = 0f;
        private const int MaxReplyTokens = 700;
        private const int MaxAnswerLength = 2000;
        private const int MaxToolNameLength = 40;

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly IUserAiService _userAi;
        private readonly AssistantQueryTools _tools;
        private readonly IUserService _userService;
        private readonly AssistantOptions _options;

        public AssistantService(
            IUserAiService userAi, AssistantQueryTools tools, IUserService userService, AssistantOptions options)
        {
            _userAi = userAi;
            _tools = tools;
            _userService = userService;
            _options = options;
        }

        public async Task<AssistantAnswer> AskAsync(
            Guid userId, string question, string? timeZoneId, CancellationToken cancellationToken = default)
        {
            question = question?.Trim() ?? string.Empty;
            if (question.Length == 0)
                throw new ArgumentException("The question is empty.", nameof(question));
            if (question.Length > _options.MaxQuestionLength)
                throw new ArgumentException($"The question may be at most {_options.MaxQuestionLength} characters.", nameof(question));

            // Fails fast (400) when neither the user nor the server has a usable AI key
            var ai = await _userAi.GetAsync(userId);
            var user = await _userService.GetUserByIdAsync(userId)
                ?? throw new UnauthorizedAccessException("User not found.");

            var timeZone = UserTimeZone.Find(timeZoneId);
            var context = new AssistantToolContext(userId, timeZone, user.DefaultCurrency);
            var systemPrompt = AssistantPrompt.BuildSystemPrompt(
                _tools.Catalog, TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone), timeZone.Id,
                user.DefaultCurrency.ToString(), _options.MaxToolCalls);

            var lease = await _userAi.ReserveAsync(userId);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_options.Timeout);
            try
            {
                return await RunLoopAsync(ai, systemPrompt, question, context, timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                Log.Warn("Assistant timed out after {Timeout} for user {UserId}", _options.Timeout, userId);
                await lease.RefundAsync();
                throw new TimeoutException("The assistant took too long to answer. Please try a simpler question.");
            }
            catch
            {
                await lease.RefundAsync();
                throw;
            }
        }

        private async Task<AssistantAnswer> RunLoopAsync(
            IAiService ai, string systemPrompt, string question, AssistantToolContext context, CancellationToken ct)
        {
            var exchanges = new List<AssistantToolExchange>();
            AssistantTable? lastTable = null;

            while (true)
            {
                var callsLeft = _options.MaxToolCalls - exchanges.Count;
                var reply = await AskModelAsync(ai, systemPrompt, AssistantPrompt.BuildTurn(question, exchanges, callsLeft), ct);

                if (reply.IsAnswer)
                    return BuildAnswer(reply, lastTable);

                if (callsLeft <= 0)
                {
                    Log.Warn("Assistant hit the limit of {MaxToolCalls} tool calls for user {UserId}", _options.MaxToolCalls, context.UserId);
                    throw new AssistantUnavailableException("The assistant needed too many steps. Please ask a more specific question.");
                }

                var (exchange, table) = await RunToolAsync(reply, exchanges.Count + 1, context, ct);
                exchanges.Add(exchange);
                lastTable = table ?? lastTable;
            }
        }

        /// <summary>Gets one valid protocol reply, retrying once when the model returns nothing usable.</summary>
        private static async Task<AssistantModelReply> AskModelAsync(IAiService ai, string systemPrompt, string turn, CancellationToken ct)
        {
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                var reply = await ai.ProcessAsync<AssistantModelReply>(turn, systemPrompt, Temperature, MaxReplyTokens, ct).WaitAsync(ct);
                if (reply is { IsAnswer: true } or { IsToolRequest: true })
                    return reply;
                Log.Warn("Assistant got an unusable reply from {Provider}/{Model} (attempt {Attempt})", ai.Name, ai.Model, attempt);
            }
            throw new AssistantUnavailableException("The AI did not return a usable answer. Please try again.");
        }

        private async Task<(AssistantToolExchange Exchange, AssistantTable? Table)> RunToolAsync(
            AssistantModelReply reply, int index, AssistantToolContext context, CancellationToken ct)
        {
            var name = reply.Tool!.Trim();
            var label = IsPlainToolName(name) ? name : "invalid";
            Log.Info("Assistant tool call {Index}: {Tool} ({ArgNames}) for user {UserId}", index, label, DescribeArgNames(reply), context.UserId);

            try
            {
                var table = await _tools.RunAsync(name, reply.Args, context, ct);
                return (new AssistantToolExchange(index, label, AssistantPrompt.SerializeData(table), false), table);
            }
            catch (AssistantToolException ex)
            {
                Log.Warn("Assistant tool call {Index} ({Tool}) rejected: {Reason}", index, label, ex.Message);
                return (new AssistantToolExchange(index, label, AssistantPrompt.SerializeData(new { error = ex.Message }), true), null);
            }
        }

        private static AssistantAnswer BuildAnswer(AssistantModelReply reply, AssistantTable? table)
        {
            var answer = reply.Answer!.Trim();
            if (answer.Length > MaxAnswerLength)
                answer = answer[..MaxAnswerLength];

            var data = table is { Rows.Count: > 0 } ? table : null;
            var wantsChart = string.Equals(reply.Chart, AssistantChart.Bar, StringComparison.OrdinalIgnoreCase);
            var chart = wantsChart && data is { Rows.Count: > 1 } ? data.SuggestedChart : null;
            return new AssistantAnswer(answer, data, chart);
        }

        // Model-supplied names only reach the prompt and logs when they are plain identifiers
        private static bool IsPlainToolName(string name) =>
            name.Length is > 0 and <= MaxToolNameLength && name.All(c => c is (>= 'a' and <= 'z') or '_');

        private static bool IsPlainArgName(string name) =>
            name.Length is > 0 and <= MaxToolNameLength && name.All(char.IsAsciiLetter);

        // Argument values can carry the user's words (e.g. a merchant in "text"), so only the names are logged
        private static string DescribeArgNames(AssistantModelReply reply) =>
            reply.Args is { ValueKind: JsonValueKind.Object } args
                ? string.Join(", ", args.EnumerateObject().Select(p => IsPlainArgName(p.Name) ? p.Name : "invalid"))
                : "";
    }
}
