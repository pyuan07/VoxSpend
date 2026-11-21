using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using NLog;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.Core.Services.Ai
{
    public abstract class BaseAiService : IAiService
    {
        protected readonly ILogger _logger; 
        public abstract string Name { get; }

        protected BaseAiService()
        {
            _logger = LogManager.GetCurrentClassLogger();
        }

        public async Task<T?> ProcessAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300)
        {
            try
            {
                _logger.Debug($"AI Input - System Prompt: {systemPrompt}");
                _logger.Debug($"AI Input - User Text: {inputText}");
                _logger.Debug($"AI Parameters - Temperature: {temperature}, MaxTokens: {maxTokens}");

                string jsonResponse = await GetModelResponseAsync(inputText, systemPrompt, temperature, maxTokens);

                _logger.Debug($"AI Output: {jsonResponse}");

                return DeserializeResponse<T>(jsonResponse);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in ProcessAsync: {ex.Message}");
                return default;
            }
        }

        public async Task<IEnumerable<T>?> ProcessCollectionAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300)
        {
            try
            {
                _logger.Debug($"AI Collection Input - System Prompt: {systemPrompt}");
                _logger.Debug($"AI Collection Input - User Text: {inputText}");
                _logger.Debug($"AI Collection Parameters - Temperature: {temperature}, MaxTokens: {maxTokens}");

                string jsonResponse = await GetModelResponseAsync(inputText, systemPrompt, temperature, maxTokens);

                _logger.Debug($"AI Collection Output: {jsonResponse}");

                return DeserializeResponse<IEnumerable<T>>(jsonResponse);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in ProcessCollectionAsync: {ex.Message}");
                return null;
            }
        }

        protected abstract Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens);

        protected T? DeserializeResponse<T>(string jsonContent)
        {
            // Clean up the JSON content (remove markdown code blocks if present)
            jsonContent = CleanJsonContent(jsonContent);

            // If T is string, return the raw content directly
            if (typeof(T) == typeof(string))
            {
                return (T)(object)jsonContent;
            }

            try
            {
                // Deserialize to the requested type
                return JsonSerializer.Deserialize<T>(jsonContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    // Models sometimes quote numbers ("12.50")
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                });
            }
            catch (JsonException ex)
            {
                _logger.Error(ex, $"JSON deserialization error: {ex.Message}. Content: {jsonContent}");
                return default;
            }
        }

        protected string CleanJsonContent(string jsonContent)
        {
            if (string.IsNullOrWhiteSpace(jsonContent))
                return string.Empty;

            jsonContent = jsonContent.Trim();

            // Remove markdown code blocks if present
            if (jsonContent.StartsWith("```json"))
                jsonContent = jsonContent.Substring(7);
            else if (jsonContent.StartsWith("```"))
                jsonContent = jsonContent.Substring(3);

            if (jsonContent.EndsWith("```"))
                jsonContent = jsonContent.Substring(0, jsonContent.Length - 3);

            jsonContent = jsonContent.Trim();

            // Reasoning models sometimes add text around the JSON; keep only the outermost object or array
            int start = jsonContent.IndexOfAny(new[] { '{', '[' });
            int end = jsonContent.LastIndexOfAny(new[] { '}', ']' });
            bool hasSurroundingText = start > 0 || end < jsonContent.Length - 1;
            if (start >= 0 && end > start && hasSurroundingText)
                jsonContent = jsonContent.Substring(start, end - start + 1);

            return jsonContent;
        }
    }
}