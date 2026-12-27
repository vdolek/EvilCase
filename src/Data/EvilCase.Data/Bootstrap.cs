using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace EvilBrains.EvilCase.Data;

public static class Bootstrap
{
    public static IServiceCollection AddEvilCaseData(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddScoped<UserWriteInterceptor>();
        serviceCollection.AddScoped<HistoryUserInterceptor>();

        serviceCollection.AddDbContext<ApplicationDbContext>(
            static (serviceProvider, options) =>
            {
                var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                var connectionStringSection = configuration.GetRequiredSection("EvilBrains:EvilCase:ConnectionString");
                var connectionString = connectionStringSection.Value ?? throw new InvalidOperationException("Connection string not found");

                var connectionStringBuilder = new NpgsqlConnectionStringBuilder(connectionString) { GssEncryptionMode = GssEncryptionMode.Disable };

                options.UseNpgsql(
                    connectionStringBuilder.ConnectionString,
                    static npgsql =>
                    {
                        npgsql.UseEvilCaseMigrations();

                        // The event lands in the log store as an entry of its own for every query.
                        npgsql.ConfigureDataSource(
                            static source => source.ConfigureTracing(
                                static tracing => tracing
                                    .EnableFirstResponseEvent(false)
                                    .ConfigureCommandSpanNameProvider(static command => SqlSpanName.Of(command.CommandText))
                                    .ConfigureBatchSpanNameProvider(SqlSpanName.Of)));
                    });
                options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
                options.AddInterceptors(
                    serviceProvider.GetRequiredService<UserWriteInterceptor>(),
                    serviceProvider.GetRequiredService<HistoryUserInterceptor>());

                var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
                if (environment.IsDevelopment())
                {
                    options.EnableSensitiveDataLogging();
                    options.EnableDetailedErrors();
                }
            });

        serviceCollection.AddScoped<IDatabaseMigrator, DatabaseMigrator>();
        serviceCollection.AddScoped<IDbSession, DbSession>();

        return serviceCollection;
    }

    public static IHealthChecksBuilder AddEvilCaseDataHealthChecks(this IHealthChecksBuilder builder, params string[] tags)
    {
        builder.AddDbContextCheck<ApplicationDbContext>("database", tags: tags);

        return builder;
    }

    public static async Task MigrateEvilCaseDatabase(this IHost host, CancellationToken token)
    {
        await using var scope = host.Services.CreateAsyncScope();

        var migrator = scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>();
        await migrator.Migrate(token);
    }
}
