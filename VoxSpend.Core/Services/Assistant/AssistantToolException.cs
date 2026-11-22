namespace VoxSpend.Core.Services.Assistant
{
    /// <summary>
    /// The model asked for a tool that does not exist or passed invalid arguments.
    /// The message is sent back to the model as the tool result so it can correct itself.
    /// </summary>
    public class AssistantToolException : Exception
    {
        public AssistantToolException(string message) : base(message)
        {
        }
    }

    /// <summary>The assistant could not produce an answer (no valid reply, or the tool-call limit was reached).</summary>
    public class AssistantUnavailableException : InvalidOperationException
    {
        public AssistantUnavailableException(string message) : base(message)
        {
        }
    }
}
