using Microsoft.Extensions.DependencyInjection.Extensions;
using VoxSpend.Core.Configuration;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.Assistant;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Core.Services.Demo;
using VoxSpend.Core.Services.OAuth;
using VoxSpend.Core.Services.UserAi;

namespace VoxSpend.WebApi.Extensions;

public static class ApplicationServicesExtensions
{
    public static IServiceCollection AddVoxSpendApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Auth services
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        // Stateless (reads config once); singleton avoids rebuilding the allow-list on every request
        services.AddSingleton<IUriValidationService, UriValidationService>();
        // Email: SendGrid when an API key is configured, otherwise log-only (no email is sent)
        var sendGridKey = configuration[SendGridEmailSender.ApiKeySetting];
        if (ConfigurationPlaceholder.IsUsable(sendGridKey))
        {
            services.AddHttpClient<IEmailSender, SendGridEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(15));
        }
        else
        {
            services.AddScoped<IEmailSender, LoggingEmailSender>();
        }
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddSingleton(configuration.GetSection(DemoOptions.SectionName).Get<DemoOptions>() ?? new DemoOptions());
        services.AddScoped<IDemoService, DemoService>();

        // OAuth
        services.AddScoped<GoogleOAuthService>();
        services.AddScoped<MicrosoftOAuthService>();
        services.AddScoped<IOAuthServiceFactory, OAuthServiceFactory>();

        // Domain services
        services.AddScoped<IAccountBalanceService, AccountBalanceService>();
        services.AddScoped<ITransactionAnalyticsService, TransactionAnalyticsService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ITransactionProcessingService, TransactionProcessingService>();
        services.AddScoped<IBudgetService, BudgetService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<VoxSpend.Core.Services.Currency.ITransactionCurrencyConverter, VoxSpend.Core.Services.Currency.TransactionCurrencyConverter>();
        services.AddScoped<ITransferService, TransferService>();

        // AI: AiSettings:DefaultProvider picks the provider; each AiSettings:<Provider> section with an ApiKey can be chosen per request.
        // Each provider gets its own resilience handler + circuit breaker so rate-limiting or outages on one
        // provider cannot trip the circuit for healthy providers, and user BYOK calls don't trip server circuits.
        var aiAttemptTimeout = TimeSpan.FromSeconds(configuration.GetValue("AiSettings:AttemptTimeoutSeconds", 60));
        var aiTotalTimeout = TimeSpan.FromSeconds(configuration.GetValue("AiSettings:TotalTimeoutSeconds", 150));
        var aiMaxRetries = configuration.GetValue("AiSettings:MaxRetries", 2);
        foreach (var provider in AiProviders.All)
        {
            services.AddHttpClient(AiServiceProvider.HttpClientNameFor(provider), client =>
                {
                    client.Timeout = Timeout.InfiniteTimeSpan;
                    client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
                })
                .AddStandardResilienceHandler(options =>
                {
                    options.AttemptTimeout.Timeout = aiAttemptTimeout;
                    options.TotalRequestTimeout.Timeout = aiTotalTimeout;
                    options.Retry.MaxRetryAttempts = aiMaxRetries;
                    options.CircuitBreaker.SamplingDuration = aiAttemptTimeout * 2;
                });
        }

        services.AddHttpClient(AiServiceProvider.ByokHttpClientName, client =>
        {
            client.Timeout = aiAttemptTimeout;
            client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
        });
        services.AddSingleton<IAiServiceProvider, AiServiceProvider>();
        services.AddSingleton<IApiKeyProtector, AesGcmApiKeyProtector>();
        services.AddScoped<IUserAiService, UserAiService>();

        // "Ask your data": the AI may only call the fixed read-only tools in AssistantQueryTools
        services.AddSingleton(new AssistantOptions
        {
            MaxToolCalls = Math.Clamp(configuration.GetValue("Assistant:MaxToolCalls", 4), 1, 8),
            Timeout = TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("Assistant:TimeoutSeconds", 45), 5, 120)),
        });
        services.AddScoped<AssistantQueryTools>();
        services.AddScoped<IAssistantService, AssistantService>();

        // Currency rate HttpClient
        services.AddHttpClient<ICurrencyRateService, CurrencyRateService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
        });

        // Background services
        services.AddHostedService<ExchangeRateBackgroundService>();

        if (configuration.GetValue<bool>("FeatureFlags:EnableRecurringTransactions", false))
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddScoped<IRecurringTransactionService, RecurringTransactionService>();
            services.AddHostedService<RecurringTransactionBackgroundService>();
        }

        return services;
    }
}
