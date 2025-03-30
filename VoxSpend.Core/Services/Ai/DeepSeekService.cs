using Microsoft.Extensions.Configuration;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace VoxSpend.Core.Services.Ai
{
    public class DeepSeekService : BaseAiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiEndpoint;
        private readonly string _modelName;

        public override string Name => "DeepSeek";

        public DeepSeekService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            var apiKey = configuration["AiSettings:DeepSeek:ApiKey"];
            _apiEndpoint = configuration["AiSettings:DeepSeek:Endpoint"];
            _modelName = configuration["AiSettings:DeepSeek:ModelName"] ?? "deepseek-v3";

            // Set up headers
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        protected override async Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens)
        {
            // Prepare the request to DeepSeek AI
            var requestBody = new
            {
                model = _modelName,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = inputText }
                },
                temperature,
                max_tokens = maxTokens
            };

            var content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json");

            // Make the request to DeepSeek AI
            var response = await _httpClient.PostAsync(_apiEndpoint, content);

            // Ensure the request was successful
            response.EnsureSuccessStatusCode();

            // Parse the response
            var responseContent = await response.Content.ReadAsStringAsync();
            var aiResponse = JsonSerializer.Deserialize<DeepSeekResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            // Return the content
            return aiResponse.Choices[0].Message.Content.Trim();
        }

        private class DeepSeekResponse
        {
            public Choice[] Choices { get; set; }

            public class Choice
            {
                public Message Message { get; set; }
            }

            public class Message
            {
                public string Content { get; set; }
            }
        }
    }
}
