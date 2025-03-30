using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Services.Ai;

namespace VoxSpend.Core.Interfaces.AI
{
    /// <summary>
    /// Interface for OpenRouter AI service that provides access to multiple AI models through a unified API
    /// </summary>
    public interface IOpenRouterService : IAiService
    {
        /// <summary>
        /// Process text with OpenRouter API using streaming response
        /// </summary>
        /// <param name="inputText">The user input text to process</param>
        /// <param name="systemPrompt">The system prompt for the AI</param>
        /// <param name="onPartialResponse">Callback to handle partial responses from the stream</param>
        /// <param name="temperature">Temperature setting for response randomness</param>
        /// <param name="maxTokens">Maximum tokens to generate</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>The complete concatenated response</returns>
        Task<string> ProcessStreamingAsync(
            string inputText,
            string systemPrompt,
            Action<string> onPartialResponse,
            float temperature = 0.1f,
            int maxTokens = 300,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Process request with tools/functions
        /// </summary>
        /// <param name="inputText">The user input text to process</param>
        /// <param name="systemPrompt">The system prompt for the AI</param>
        /// <param name="tools">List of tools/functions to make available to the model</param>
        /// <param name="temperature">Temperature setting for response randomness</param>
        /// <param name="maxTokens">Maximum tokens to generate</param>
        /// <returns>The AI response containing the function calls</returns>
        Task<OpenRouterService.ToolCallResponse?> ProcessWithToolsAsync(
            string inputText,
            string systemPrompt,
            List<OpenRouterService.Tool> tools,
            float temperature = 0.1f,
            int maxTokens = 300);

        /// <summary>
        /// Continue a conversation after a tool has been executed
        /// </summary>
        /// <param name="messages">Previous conversation messages including user, assistant, and tool messages</param>
        /// <param name="temperature">Temperature setting for response randomness</param>
        /// <param name="maxTokens">Maximum tokens to generate</param>
        /// <returns>The AI response to the tool results</returns>
        Task<string> ContinueWithToolResultsAsync(
            List<OpenRouterService.MessageRequest> messages,
            float temperature = 0.1f,
            int maxTokens = 300);

        /// <summary>
        /// Process an image with text using multimodal capabilities
        /// </summary>
        /// <param name="promptText">The prompt text to accompany the image</param>
        /// <param name="imageData">Base64 encoded image data or URL to the image</param>
        /// <param name="systemPrompt">Optional system prompt to guide the AI</param>
        /// <param name="imageDetail">Detail level for image processing (auto, low, high)</param>
        /// <param name="temperature">Temperature setting for response randomness</param>
        /// <param name="maxTokens">Maximum tokens to generate</param>
        /// <returns>The AI's description or analysis of the image</returns>
        Task<string> ProcessImageAsync(
            string promptText,
            string imageData,
            string systemPrompt = "",
            string imageDetail = "auto",
            float temperature = 0.1f,
            int maxTokens = 300);

        /// <summary>
        /// Process multiple images with text using multimodal capabilities
        /// </summary>
        /// <param name="promptText">The prompt text to accompany the images</param>
        /// <param name="images">List of image data (URLs or base64)</param>
        /// <param name="systemPrompt">Optional system prompt to guide the AI</param>
        /// <param name="imageDetail">Detail level for image processing (auto, low, high)</param>
        /// <param name="temperature">Temperature setting for response randomness</param>
        /// <param name="maxTokens">Maximum tokens to generate</param>
        /// <returns>The AI's description or analysis of the images</returns>
        Task<string> ProcessMultipleImagesAsync(
            string promptText,
            List<string> images,
            string systemPrompt = "",
            string imageDetail = "auto",
            float temperature = 0.1f,
            int maxTokens = 300);
    }
}