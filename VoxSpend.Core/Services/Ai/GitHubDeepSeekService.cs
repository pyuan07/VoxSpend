using Azure;
using Azure.AI.Inference;
using Microsoft.Extensions.Configuration;
using NLog;

namespace VoxSpend.Core.Services.Ai
{
    public class GitHubDeepSeekService : BaseAiService
    {
        private readonly ChatCompletionsClient _client;
        private readonly string _model;

        public override string Name => "GitHub_Azure_Models";

        public GitHubDeepSeekService(IConfiguration configuration)
        {
            var endpoint = new Uri("https://models.inference.ai.azure.com");
            var githubToken = configuration["AiSettings:GitHub:Token"];
            var credential = new AzureKeyCredential(githubToken);
            _model = configuration["AISettings:GitHub:Model"] ?? "DeepSeek-V3";

            _client = new ChatCompletionsClient(
                endpoint,
                credential,
                new AzureAIInferenceClientOptions());
        }

        protected override async Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens)
        {
            // Set up the request options
            var requestOptions = new ChatCompletionsOptions()
            {
                Messages =
                {
                    new ChatRequestSystemMessage(systemPrompt),
                    new ChatRequestUserMessage(inputText)
                },
                Model = _model,
                Temperature = temperature,
                MaxTokens = maxTokens
            };

            // Get the completion from the model
            Response<ChatCompletions> response = await _client.CompleteAsync(requestOptions);

            // Extract the content from the response
            return response.Value.Content.Trim();
        }
    }
}