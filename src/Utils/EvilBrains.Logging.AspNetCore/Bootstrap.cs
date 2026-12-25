using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EvilBrains.Logging.AspNetCore;

public static class Bootstrap
{
    public static IServiceCollection AddClientLogWriter(this IServiceCollection services, string clientCategory)
    {
        return services.AddSingleton<IClientLogWriter>(
            provider => new ClientLogWriter(provider.GetRequiredService<ILoggerFactory>().CreateLogger(clientCategory)));
    }
}
