using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.WebApi.Extensions;

public static class VoiceServicesExtensions
{
    public static IServiceCollection AddVoxSpendVoiceServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Named HttpClients for voice providers
        services.AddHttpClient("VoskDownload", client =>
        {
            client.Timeout = TimeSpan.FromMinutes(30);
            client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
        });

        services.AddHttpClient("Deepgram", client =>
        {
            client.Timeout = TimeSpan.FromMinutes(1);
            client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
        });

        services.AddHttpClient("AzureSpeech", client =>
        {
            client.Timeout = TimeSpan.FromMinutes(2);
            client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
        });

        // Register all voice service implementations
        services.AddScoped<VoskVoiceService>();
        services.AddScoped<DeepgramVoiceService>();
        services.AddScoped<AzureSpeechVoiceService>();
        services.AddScoped<IVoiceServiceProvider>(sp =>
            new VoiceServiceProvider(sp.GetRequiredService<IConfiguration>(), sp));

        // Bind the active IVoiceService based on configuration
        var provider = configuration["VoiceSettings:DefaultProvider"] ?? "vosk";

        if (string.Equals(provider, "deepgram", StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IVoiceService>(sp => sp.GetRequiredService<DeepgramVoiceService>());
        }
        else if (string.Equals(provider, "azure", StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IVoiceService>(sp => sp.GetRequiredService<AzureSpeechVoiceService>());
        }
        else
        {
            services.AddScoped<IVoiceService>(sp => sp.GetRequiredService<VoskVoiceService>());
        }

        return services;
    }
}
