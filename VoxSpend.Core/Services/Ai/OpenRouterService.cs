using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using NLog;

namespace VoxSpend.Core.Services.Ai
{
    /// <summary>
    /// Service to interact with OpenRouter AI API
    /// OpenRouter provides a unified API for accessing multiple AI models through a single endpoint
    /// 
    /// Sample Usage:
    /// 
    /// 1. Basic text completion:
    /// <code>
    /// var result = await _openRouterService.ProcessAsync&lt;string&gt;(
    ///     "Extract the expense amount from this receipt: Food $45.99, Taxi $12.50", 
    ///     "You are a finance assistant. Extract financial data from text.");
    /// </code>
    /// 
    /// 2. Streaming response:
    /// <code>
    /// await _openRouterService.ProcessStreamingAsync(
    ///     "Summarize this expense report in 3 bullet points", 
    ///     "You are a finance assistant.",
    ///     partialResponse => Console.Write(partialResponse));
    /// </code>
    /// 
    /// 3. Function/tool calling:
    /// <code>
    /// var tools = new List&lt;OpenRouterService.Tool&gt; {
    ///     new OpenRouterService.Tool {
    ///         Function = new OpenRouterService.FunctionDefinition {
    ///             Name = "categorize_expense",
    ///             Description = "Categorize an expense",
    ///             Parameters = new {
    ///                 type = "object",
    ///                 properties = new {
    ///                     category = new {
    ///                         type = "string",
    ///                         description = "The expense category"
    ///                     },
    ///                     amount = new {
    ///                         type = "number",
    ///                         description = "The expense amount"
    ///                     }
    ///                 },
    ///                 required = new[] { "category", "amount" }
    ///             }
    ///         }
    ///     }
    /// };
    /// 
    /// var result = await _openRouterService.ProcessWithToolsAsync(
    ///     "Categorize this expense: Uber ride for $23.50", 
    ///     "You are a finance assistant.",
    ///     tools);
    /// </code>
    /// 
    /// 4. Image processing:
    /// <code>
    /// var description = await _openRouterService.ProcessImageAsync(
    ///     "What items are on this receipt?",
    ///     imageData, // URL or base64 encoded image data
    ///     "You are a finance assistant. Identify items and prices on receipts.");
    /// </code>
    /// </summary>
    public class OpenRouterService : BaseAiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiEndpoint;
        private readonly string _modelName;
        private readonly string _siteUrl;
        private readonly string _siteName;
        private readonly ILogger _logger;

        public override string Name => "OpenRouter";

        public OpenRouterService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = LogManager.GetLogger(GetType().FullName);
            var apiKey = configuration["AiSettings:OpenRouter:ApiKey"];
            _apiEndpoint = configuration["AiSettings:OpenRouter:Endpoint"] ?? "https://openrouter.ai/api/v1/chat/completions";
            _modelName = configuration["AiSettings:OpenRouter:ModelName"] ?? "openai/gpt-4o";
            _siteUrl = configuration["AiSettings:OpenRouter:SiteUrl"] ?? "https://voxspend.app";
            _siteName = configuration["AiSettings:OpenRouter:SiteName"] ?? "VoxSpend";

            // Set up headers
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            _httpClient.DefaultRequestHeaders.Add("HTTP-Referer", _siteUrl);
            _httpClient.DefaultRequestHeaders.Add("X-Title", _siteName);
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        protected override async Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens)
        {
            try
            {
                // Prepare the request to OpenRouter API
                var requestBody = new
                {
                    model = _modelName,
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = inputText }
                    },
                    temperature,
                    max_tokens = maxTokens,
                    stream = false // Ensure streaming is off for the standard response
                };

                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json");

                // Make the request to OpenRouter API
                var response = await _httpClient.PostAsync(_apiEndpoint, content);

                // Ensure the request was successful
                response.EnsureSuccessStatusCode();

                // Parse the response
                var responseContent = await response.Content.ReadAsStringAsync();
                var aiResponse = JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                // Return the content
                return aiResponse?.Choices?[0]?.Message?.Content?.Trim() ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in OpenRouter GetModelResponseAsync: {ex.Message}");
                throw;
            }
        }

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
        public async Task<string> ProcessStreamingAsync(
            string inputText,
            string systemPrompt,
            Action<string> onPartialResponse,
            float temperature = 0.1f,
            int maxTokens = 300,
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.Debug($"OpenRouter Streaming Input - System Prompt: {systemPrompt}");
                _logger.Debug($"OpenRouter Streaming Input - User Text: {inputText}");
                _logger.Debug($"OpenRouter Streaming Parameters - Temperature: {temperature}, MaxTokens: {maxTokens}");

                // Prepare the request
                var requestBody = new
                {
                    model = _modelName,
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = inputText }
                    },
                    temperature,
                    max_tokens = maxTokens,
                    stream = true // Enable streaming
                };

                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json");

                // Make the streaming request
                var request = new HttpRequestMessage(HttpMethod.Post, _apiEndpoint)
                {
                    Content = content
                };

                // Use SendAsync with HttpCompletionOption.ResponseHeadersRead to start processing before
                // the entire response is received
                using var response = await _httpClient.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

                response.EnsureSuccessStatusCode();

                using var stream = await response.Content.ReadAsStreamAsync();
                using var reader = new StreamReader(stream);

                var completeResponse = new StringBuilder();

                // Process the stream line by line
                string line;
                while ((line = await reader.ReadLineAsync()) != null && !cancellationToken.IsCancellationRequested)
                {
                    // Skip empty lines and comments
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith(":"))
                        continue;

                    // Remove the "data: " prefix
                    if (line.StartsWith("data: "))
                        line = line.Substring("data: ".Length);

                    // Check for the [DONE] marker
                    if (line.Trim() == "[DONE]")
                        break;

                    try
                    {
                        // Parse the JSON response
                        var streamResponse = JsonSerializer.Deserialize<OpenRouterResponse>(line, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                        // Get the content from the delta
                        var content1 = streamResponse?.Choices?[0]?.Delta?.Content;
                        if (!string.IsNullOrEmpty(content1))
                        {
                            completeResponse.Append(content1);
                            onPartialResponse(content1);
                        }
                    }
                    catch (JsonException ex)
                    {
                        _logger.Error(ex, $"Error parsing stream JSON: {ex.Message}. Line: {line}");
                    }
                }

                var fullResponse = completeResponse.ToString();
                _logger.Debug($"OpenRouter Streaming Output: {fullResponse}");
                return fullResponse;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in OpenRouter ProcessStreamingAsync: {ex.Message}");
                throw;
            }
        }
        
        /// <summary>
        /// Process request with tools/functions
        /// </summary>
        /// <param name="inputText">The user input text to process</param>
        /// <param name="systemPrompt">The system prompt for the AI</param>
        /// <param name="tools">List of tools/functions to make available to the model</param>
        /// <param name="temperature">Temperature setting for response randomness</param>
        /// <param name="maxTokens">Maximum tokens to generate</param>
        /// <returns>The AI response containing the function calls</returns>
        public async Task<ToolCallResponse?> ProcessWithToolsAsync(
            string inputText, 
            string systemPrompt, 
            List<Tool> tools,
            float temperature = 0.1f, 
            int maxTokens = 300)
        {
            try
            {
                _logger.Debug($"OpenRouter Tool Calling - System Prompt: {systemPrompt}");
                _logger.Debug($"OpenRouter Tool Calling - User Text: {inputText}");
                _logger.Debug($"OpenRouter Tool Calling - Tools Count: {tools.Count}");
                
                // Prepare the request
                var requestBody = new
                {
                    model = _modelName,
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = inputText }
                    },
                    temperature,
                    max_tokens = maxTokens,
                    stream = false,
                    tools = tools,
                    tool_choice = "auto" // Let the model decide whether to use tools
                };
                
                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody, new JsonSerializerOptions 
                    { 
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull 
                    }),
                    Encoding.UTF8,
                    "application/json");
                
                // Make the request
                var response = await _httpClient.PostAsync(_apiEndpoint, content);
                
                // Ensure the request was successful
                response.EnsureSuccessStatusCode();
                
                // Parse the response
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.Debug($"OpenRouter Tool Response: {responseContent}");
                
                var aiResponse = JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                if (aiResponse?.Choices == null || aiResponse.Choices.Length == 0)
                {
                    _logger.Warn("No choices returned from OpenRouter tool calling API");
                    return null;
                }
                
                var choice = aiResponse.Choices[0];
                var message = choice.Message;
                
                // Create and return a ToolCallResponse object
                var toolCallResponse = new ToolCallResponse
                {
                    Content = message.Content,
                    ToolCalls = message.ToolCalls
                };
                
                return toolCallResponse;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in OpenRouter ProcessWithToolsAsync: {ex.Message}");
                throw;
            }
        }
        
        /// <summary>
        /// Continue a conversation after a tool has been executed
        /// </summary>
        /// <param name="messages">Previous conversation messages including user, assistant, and tool messages</param>
        /// <param name="temperature">Temperature setting for response randomness</param>
        /// <param name="maxTokens">Maximum tokens to generate</param>
        /// <returns>The AI response to the tool results</returns>
        public async Task<string> ContinueWithToolResultsAsync(
            List<MessageRequest> messages,
            float temperature = 0.1f,
            int maxTokens = 300)
        {
            try
            {
                _logger.Debug($"OpenRouter Continue with Tool Results - Messages Count: {messages.Count}");
                
                // Prepare the request
                var requestBody = new
                {
                    model = _modelName,
                    messages = messages,
                    temperature,
                    max_tokens = maxTokens,
                    stream = false
                };
                
                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json");
                
                // Make the request
                var response = await _httpClient.PostAsync(_apiEndpoint, content);
                
                // Ensure the request was successful
                response.EnsureSuccessStatusCode();
                
                // Parse the response
                var responseContent = await response.Content.ReadAsStringAsync();
                var aiResponse = JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                // Return the content
                return aiResponse?.Choices?[0]?.Message?.Content?.Trim() ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in OpenRouter ContinueWithToolResultsAsync: {ex.Message}");
                throw;
            }
        }
        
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
        public async Task<string> ProcessImageAsync(
            string promptText,
            string imageData,
            string systemPrompt = "",
            string imageDetail = "auto",
            float temperature = 0.1f,
            int maxTokens = 300)
        {
            try
            {
                _logger.Debug($"OpenRouter Image Processing - Prompt: {promptText}");
                _logger.Debug($"OpenRouter Image Processing - System Prompt: {systemPrompt}");
                
                // Determine if imageData is a URL or base64
                bool isUrl = Uri.TryCreate(imageData, UriKind.Absolute, out Uri uriResult) 
                    && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
                
                if (!isUrl && !imageData.StartsWith("data:"))
                {
                    // Add data URI prefix for base64 images if not present
                    imageData = DetermineAndAddImageDataPrefix(imageData);
                }
                
                // Build the content array for the user message
                var contentArray = new List<object>
                {
                    new
                    {
                        type = "text",
                        text = promptText
                    },
                    new
                    {
                        type = "image_url",
                        image_url = new
                        {
                            url = imageData,
                            detail = imageDetail
                        }
                    }
                };
                
                // Build the messages array
                var messages = new List<object>();
                
                // Add system message if provided
                if (!string.IsNullOrEmpty(systemPrompt))
                {
                    messages.Add(new
                    {
                        role = "system",
                        content = systemPrompt
                    });
                }
                
                // Add user message with text and image
                messages.Add(new
                {
                    role = "user",
                    content = contentArray
                });
                
                // Prepare the request
                var requestBody = new
                {
                    model = _modelName,
                    messages,
                    temperature,
                    max_tokens = maxTokens,
                    stream = false
                };
                
                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody, new JsonSerializerOptions 
                    { 
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull 
                    }),
                    Encoding.UTF8,
                    "application/json");
                
                // Make the request
                var response = await _httpClient.PostAsync(_apiEndpoint, content);
                
                // Ensure the request was successful
                response.EnsureSuccessStatusCode();
                
                // Parse the response
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.Debug($"OpenRouter Image Response received (length: {responseContent.Length})");
                
                var aiResponse = JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                // Return the content
                return aiResponse?.Choices?[0]?.Message?.Content?.Trim() ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in OpenRouter ProcessImageAsync: {ex.Message}");
                throw;
            }
        }
        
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
        public async Task<string> ProcessMultipleImagesAsync(
            string promptText,
            List<string> images,
            string systemPrompt = "",
            string imageDetail = "auto",
            float temperature = 0.1f,
            int maxTokens = 300)
        {
            try
            {
                _logger.Debug($"OpenRouter Multiple Image Processing - Prompt: {promptText}");
                _logger.Debug($"OpenRouter Multiple Image Processing - Images Count: {images.Count}");
                
                // Build the content array for the user message
                var contentArray = new List<object>();
                
                // Add the text prompt
                contentArray.Add(new
                {
                    type = "text",
                    text = promptText
                });
                
                // Add each image
                foreach (var imageData in images)
                {
                    // Determine if imageData is a URL or base64
                    bool isUrl = Uri.TryCreate(imageData, UriKind.Absolute, out Uri uriResult) 
                        && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
                    
                    string imageUrl = imageData;
                    if (!isUrl && !imageData.StartsWith("data:"))
                    {
                        // Add data URI prefix for base64 images if not present
                        imageUrl = DetermineAndAddImageDataPrefix(imageData);
                    }
                    
                    contentArray.Add(new
                    {
                        type = "image_url",
                        image_url = new
                        {
                            url = imageUrl,
                            detail = imageDetail
                        }
                    });
                }
                
                // Build the messages array
                var messages = new List<object>();
                
                // Add system message if provided
                if (!string.IsNullOrEmpty(systemPrompt))
                {
                    messages.Add(new
                    {
                        role = "system",
                        content = systemPrompt
                    });
                }
                
                // Add user message with text and images
                messages.Add(new
                {
                    role = "user",
                    content = contentArray
                });
                
                // Prepare the request
                var requestBody = new
                {
                    model = _modelName,
                    messages,
                    temperature,
                    max_tokens = maxTokens,
                    stream = false
                };
                
                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody, new JsonSerializerOptions 
                    { 
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull 
                    }),
                    Encoding.UTF8,
                    "application/json");
                
                // Make the request
                var response = await _httpClient.PostAsync(_apiEndpoint, content);
                
                // Ensure the request was successful
                response.EnsureSuccessStatusCode();
                
                // Parse the response
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.Debug($"OpenRouter Multiple Image Response received (length: {responseContent.Length})");
                
                var aiResponse = JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                // Return the content
                return aiResponse?.Choices?[0]?.Message?.Content?.Trim() ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in OpenRouter ProcessMultipleImagesAsync: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Helper method to determine image type and add appropriate data URI prefix
        /// </summary>
        /// <param name="base64Data">Base64 encoded image data</param>
        /// <returns>Base64 data with appropriate data URI prefix</returns>
        private string DetermineAndAddImageDataPrefix(string base64Data)
        {
            try
            {
                // Check for common image signatures in the base64 data
                byte[] data = Convert.FromBase64String(base64Data.Substring(0, Math.Min(base64Data.Length, 100)));
                
                // Check PNG signature (89 50 4E 47 0D 0A 1A 0A)
                if (data.Length >= 8 && 
                    data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 &&
                    data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
                {
                    return $"data:image/png;base64,{base64Data}";
                }
                
                // Check JPEG signature (FF D8)
                if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xD8)
                {
                    return $"data:image/jpeg;base64,{base64Data}";
                }
                
                // Check WEBP signature (RIFF .... WEBP)
                if (data.Length >= 12 && 
                    data[0] == 0x52 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x46 &&
                    data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50)
                {
                    return $"data:image/webp;base64,{base64Data}";
                }
                
                // Default to PNG if we can't determine the type
                return $"data:image/png;base64,{base64Data}";
            }
            catch
            {
                // If we can't determine the type, default to PNG
                return $"data:image/png;base64,{base64Data}";
            }
        }

        /// <summary>
        /// Tool/Function definition for OpenRouter API
        /// </summary>
        public class Tool
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "function";
            
            [JsonPropertyName("function")]
            public FunctionDefinition Function { get; set; }
        }
        
        /// <summary>
        /// Function definition for tool calling
        /// </summary>
        public class FunctionDefinition
        {
            [JsonPropertyName("name")]
            public string Name { get; set; }
            
            [JsonPropertyName("description")]
            public string Description { get; set; }
            
            [JsonPropertyName("parameters")]
            public object Parameters { get; set; }
        }
        
        /// <summary>
        /// Response class for tool calling
        /// </summary>
        public class ToolCallResponse
        {
            public string Content { get; set; }
            public List<ToolCall> ToolCalls { get; set; }
        }
        
        /// <summary>
        /// Message request for continuing conversations
        /// </summary>
        public class MessageRequest
        {
            [JsonPropertyName("role")]
            public string Role { get; set; }
            
            [JsonPropertyName("content")]
            public string Content { get; set; }
            
            [JsonPropertyName("tool_call_id")]
            public string ToolCallId { get; set; }
            
            [JsonPropertyName("name")]
            public string Name { get; set; }
        }

        /// <summary>
        /// Classes representing the OpenRouter API response
        /// </summary>
        private class OpenRouterResponse
        {
            [JsonPropertyName("id")]
            public string Id { get; set; }

            [JsonPropertyName("choices")]
            public Choice[] Choices { get; set; }

            [JsonPropertyName("created")]
            public long Created { get; set; }

            [JsonPropertyName("model")]
            public string Model { get; set; }

            [JsonPropertyName("object")]
            public string Object { get; set; }

            [JsonPropertyName("usage")]
            public Usage? Usage { get; set; }
        }

        private class Choice
        {
            [JsonPropertyName("finish_reason")]
            public string FinishReason { get; set; }

            [JsonPropertyName("native_finish_reason")]
            public string NativeFinishReason { get; set; }

            [JsonPropertyName("message")]
            public Message Message { get; set; }

            [JsonPropertyName("delta")]
            public Delta Delta { get; set; }
        }

        private class Message
        {
            [JsonPropertyName("role")]
            public string Role { get; set; }

            [JsonPropertyName("content")]
            public string Content { get; set; }
            
            [JsonPropertyName("tool_calls")]
            public List<ToolCall> ToolCalls { get; set; }
        }
        
        public class ToolCall
        {
            [JsonPropertyName("id")]
            public string Id { get; set; }
            
            [JsonPropertyName("type")]
            public string Type { get; set; }
            
            [JsonPropertyName("function")]
            public FunctionCall Function { get; set; }
        }
        
        public class FunctionCall
        {
            [JsonPropertyName("name")]
            public string Name { get; set; }
            
            [JsonPropertyName("arguments")]
            public string Arguments { get; set; }
        }

        private class Delta
        {
            [JsonPropertyName("role")]
            public string Role { get; set; }

            [JsonPropertyName("content")]
            public string Content { get; set; }
            
            [JsonPropertyName("tool_calls")]
            public List<ToolCall> ToolCalls { get; set; }
        }

        private class Usage
        {
            [JsonPropertyName("prompt_tokens")]
            public int PromptTokens { get; set; }

            [JsonPropertyName("completion_tokens")]
            public int CompletionTokens { get; set; }

            [JsonPropertyName("total_tokens")]
            public int TotalTokens { get; set; }
        }
    }
} 