using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces.AI
{
    public interface IAiService
    {
        string Name { get; }

        Task<T?> ProcessAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300);
        Task<IEnumerable<T>?> ProcessCollectionAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300);
    }
}
