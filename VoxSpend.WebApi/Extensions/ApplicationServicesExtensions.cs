using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.Assistant;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Core.Services.OAuth;

namespace VoxSpend.WebApi.Extensions;

public static class ApplicationServicesExtensions
{
    public static IServiceCollection AddVoxSpendApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Auth services
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IAuthService, AuthService>();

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
        services.AddScoped<ICurrencyRateService, CurrencyRateService>();
        services.AddScoped<ITransferService, TransferService>();

        // AI: AiSettings:DefaultProvider picks the provider; each AiSettings:<Provider> section with an ApiKey can be chosen per request
        services.AddHttpClient(AiServiceProvider.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromMinutes(2);
            client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
        });
        services.AddSingleton<IAiServiceProvider, AiServiceProvider>();

        // "Ask your data": the AI may only call the fixed read-only tools in AssistantQueryTools
        services.AddSingleton(new AssistantOptions
        {
            MaxToolCalls = Math.Clamp(configuration.GetValue("Assistant:MaxToolCalls", 4), 1, 8),
            Timeout = TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("Assistant:TimeoutSeconds", 45), 5, 120)),
        });
        services.AddScoped<AssistantQueryTools>();
        services.AddScoped<IAssistantService, AssistantService>();

        // Currency rate HttpClient
        services.AddHttpClient<CurrencyRateService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
        });

        // Background services
        services.AddHostedService<ExchangeRateBackgroundService>();

        if (configuration.GetValue<bool>("FeatureFlags:EnableRecurringTransactions", false))
        {
            services.AddScoped<IRecurringTransactionService, RecurringTransactionService>();
            services.AddHostedService<RecurringTransactionBackgroundService>();
        }

        return services;
    }
}
