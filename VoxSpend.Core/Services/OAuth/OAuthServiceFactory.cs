using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models.OAuth;

namespace VoxSpend.Core.Services.OAuth;

/// <summary>
/// Factory for creating OAuth service instances
/// </summary>
public class OAuthServiceFactory : IOAuthServiceFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<OAuthProvider, Type> _providerServices;

    public OAuthServiceFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        
        // Register OAuth service implementations
        _providerServices = new Dictionary<OAuthProvider, Type>
        {
            { OAuthProvider.Google, typeof(GoogleOAuthService) },
            { OAuthProvider.Microsoft, typeof(MicrosoftOAuthService) }
            // Future providers can be added here:
            // { OAuthProvider.Facebook, typeof(FacebookOAuthService) },
            // { OAuthProvider.GitHub, typeof(GitHubOAuthService) }
        };
    }

    public IOAuthService GetService(OAuthProvider provider)
    {
        if (!_providerServices.TryGetValue(provider, out var serviceType))
        {
            throw new NotSupportedException($"OAuth provider '{provider}' is not supported");
        }

        var service = _serviceProvider.GetService(serviceType) as IOAuthService;
        if (service == null)
        {
            throw new InvalidOperationException($"OAuth service for provider '{provider}' is not registered in DI container");
        }

        return service;
    }

    public IEnumerable<IOAuthService> GetAvailableServices()
    {
        var availableServices = new List<IOAuthService>();

        foreach (var provider in _providerServices.Keys)
        {
            try
            {
                var service = GetService(provider);
                if (service.IsAvailableAsync().GetAwaiter().GetResult())
                {
                    availableServices.Add(service);
                }
            }
            catch
            {
                // Skip unavailable services (e.g., missing configuration)
            }
        }

        return availableServices;
    }

    public bool IsProviderSupported(OAuthProvider provider)
    {
        return _providerServices.ContainsKey(provider);
    }
}