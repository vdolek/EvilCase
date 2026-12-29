using EvilBrains.EvilCase.Ai.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Ai;

public static class Bootstrap
{
    public static IServiceCollection AddEvilCaseAi(this IServiceCollection services)
    {
        services
            .AddOptions<AiSettings>()
            .BindConfiguration(AiSettings.Section, static options => options.ErrorOnUnknownConfiguration = true)
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<AiSettings>, AiSettingsValidator>();

        // The SDK's own timeouts hold; HttpClient would cut a longer call off after 100 seconds.
        services.AddHttpClient(AnthropicProviderClient.HttpClientName, static client => client.Timeout = Timeout.InfiniteTimeSpan);

        services.AddSingleton<IAiProviderClient, AnthropicProviderClient>();
        services.AddSingleton<IAiGateway, AiGateway>();

        return services;
    }
}
