using EvilBrains.EvilCase.Api.Auth;
using EvilBrains.EvilCase.Api.Binding;
using EvilBrains.EvilCase.Api.Contract.Hosting;
using EvilBrains.EvilCase.Api.Contract.Mcp;
using EvilBrains.EvilCase.Api.HealthChecks;
using EvilBrains.EvilCase.Api.Mcp;
using EvilBrains.EvilCase.Api.Schemas;
using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Business;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using ModelContextProtocol.Protocol;
using Scalar.AspNetCore;

namespace EvilBrains.EvilCase.Api;

public static class Bootstrap
{
    private const string BearerSecurityScheme = "Bearer";

    private static readonly IEnumerable<Type> McpToolTypes =
    [
        typeof(CaseTools),
        typeof(ActTools),
        typeof(ContactTools),
        typeof(LabelTools),
        typeof(CommentTools),
        typeof(FileTools),
        typeof(FileLinkTools),
        typeof(SignatureTools),
        typeof(SearchTools),
    ];

    // A RequestDelegate: a minimal-API handler would have to bind the unused {**path}.
    private static readonly RequestDelegate NotFound = static async context =>
    {
        await Results
            .Problem(detail: "No API endpoint matches the requested path.", statusCode: StatusCodes.Status404NotFound, title: "Not Found")
            .ExecuteAsync(context);
    };

    public static IServiceCollection AddEvilCaseApi(this IServiceCollection services)
    {
        services
            .AddControllers(AddModelBinders)
            .AddApplicationPart(typeof(Bootstrap).Assembly);

        // Backs the 404 fallback below; [ApiController] builds its own responses through ProblemDetailsFactory.
        services.AddProblemDetails();

        services.AddOpenApi(static options =>
        {
            options.AddDocumentTransformer(static async (document, _, _) =>
            {
                document.Info.Title = "EvilCase API";

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>(StringComparer.Ordinal);
                document.Components.SecuritySchemes[BearerSecurityScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    Description = "A personal API token (evc_…) created in Nastavení → API tokeny.",
                };

                document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerSecurityScheme, document)] = [] }];
            });

            options.AddSchemaTransformer<EnumSchemaTransformer>();
        });

        services.AddEvilCaseBusiness();

        services.AddHealthChecks().AddEvilCaseBusinessHealthChecks(HealthCheckTags.Ready);

        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, PrincipalUserContext>();

        // Stateless: every request stands alone, so no session outlives a revoked token.
        services
            .AddMcpServer(static options => options.ServerInfo = new Implementation { Name = "EvilCase", Version = "1.0" })
            .WithHttpTransport(static options => options.Stateless = true)
            .WithEvilCaseTools(McpToolTypes)
            .WithRequestFilters(static filters => filters
                .AddListToolsFilter(McpScopeFilters.ListTools)

                // Ahead of the scope filter, so a refused call is named too.
                .AddCallToolFilter(McpRequestLog.CallTool)
                .AddCallToolFilter(McpScopeFilters.CallTool));

        return services;
    }

    public static IEndpointRouteBuilder MapEvilCaseApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();

        endpoints
            .MapMcp(McpRoute.Path)
            .RequireAuthorization(ApiTokenPolicy.Name);

        // Anonymous in every environment, so an integration reads the contract before it holds a token.
        endpoints
            .MapOpenApi()
            .AllowAnonymous();

        // Liveness runs no check: the process answering is the signal. A database check here would
        // restart every instance at once on a brief outage.
        endpoints
            .MapHealthChecks(HealthCheckPaths.Live, new HealthCheckOptions { Predicate = static _ => false })
            .AllowAnonymous();

        endpoints
            .MapHealthChecks(
                HealthCheckPaths.Ready,
                new HealthCheckOptions
                {
                    Predicate = static check => check.Tags.Contains(HealthCheckTags.Ready),
                    ResponseWriter = HealthCheckResponseWriter.Write,

                    // Degraded is 200 by default, which would keep an instance in rotation on a partial failure.
                    ResultStatusCodes = { [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable },
                })
            .AllowAnonymous();

        // Anonymous, so a deployment is checked without an account.
        endpoints
            .MapGet("/version", static () => BuildInfo.Current)
            .AllowAnonymous();

        // The literal segment outranks the host's index.html fallback.
        endpoints
            .MapFallback("/api/{**path}", NotFound)
            .AllowAnonymous();

        return endpoints;
    }

    public static IEndpointRouteBuilder MapEvilCaseApiReference(this IEndpointRouteBuilder endpoints)
    {
        // Anonymous, so mapped in Development only.
        endpoints
            .MapScalarApiReference()
            .AllowAnonymous();

        return endpoints;
    }

    private static void AddModelBinders(MvcOptions options)
    {
        // Ahead of the list binder, behind every binder a binding source picks.
        var collections = options.ModelBinderProviders.IndexOf(
            options.ModelBinderProviders.First(static provider => provider is CollectionModelBinderProvider));

        options.ModelBinderProviders.Insert(collections, new ReadOnlyListModelBinderProvider());

        var enums = options.ModelBinderProviders.IndexOf(
            options.ModelBinderProviders.First(static provider => provider is EnumTypeModelBinderProvider));

        options.ModelBinderProviders[enums] = new EnumNameModelBinderProvider(options.ModelBinderProviders[enums]);
    }
}
