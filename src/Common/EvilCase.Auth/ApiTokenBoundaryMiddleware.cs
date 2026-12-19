using System.Security.Claims;
using EvilBrains.EvilCase.Api.Contract.ApiTokens;
using EvilBrains.EvilCase.Api.Contract.Mcp;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Domain.ApiTokens;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog;

namespace EvilBrains.EvilCase.Auth;

/// <summary>
/// Runs after authentication on every path, anonymous endpoints included: a token never reaches sign-in or
/// its own management, and a read-only token never writes through the REST API. Everything a token's request logs, the request
/// completion event included, carries the token's id and name.
/// </summary>
internal sealed class ApiTokenBoundaryMiddleware(RequestDelegate next, ILogger<ApiTokenBoundaryMiddleware> logger)
{
    private const string ApiTokenIdProperty = "ApiTokenId";

    private const string ApiTokenNameProperty = "ApiTokenName";

    public async Task Invoke(HttpContext context, IDiagnosticContext diagnosticContext)
    {
        var user = context.User;

        if (user.FindFirstValue(AuthClaims.ApiTokenId) is not { } apiTokenId)
        {
            await next(context);
            return;
        }

        var apiTokenName = user.FindFirstValue(AuthClaims.ApiTokenName);

        using var scope = logger.BeginScope(new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            [ApiTokenIdProperty] = apiTokenId,
            [ApiTokenNameProperty] = apiTokenName,
        });

        // The request completion event is written outside this scope.
        diagnosticContext.Set(ApiTokenIdProperty, apiTokenId);
        diagnosticContext.Set(ApiTokenNameProperty, apiTokenName);

        if (Refusal(context.Request, user) is not { } detail)
        {
            await next(context);
            return;
        }

        await Results
            .Problem(detail: detail, statusCode: StatusCodes.Status403Forbidden, title: "Forbidden")
            .ExecuteAsync(context);
    }

    private static string? Refusal(HttpRequest request, ClaimsPrincipal user)
    {
        if (request.Path.StartsWithSegments(AuthRoute.Path, StringComparison.OrdinalIgnoreCase)
            || request.Path.StartsWithSegments(ApiTokenRoute.Path, StringComparison.OrdinalIgnoreCase))
        {
            return "An API token cannot reach sign-in or API token management.";
        }

        // Every MCP message is a POST; the MCP server holds a read-only token to its read tools itself.
        if (request.Path.StartsWithSegments(McpRoute.Path, StringComparison.OrdinalIgnoreCase))
            return null;

        var write = !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) && !HttpMethods.IsOptions(request.Method);

        if (write && !string.Equals(user.FindFirstValue(AuthClaims.ApiTokenScope), nameof(ApiTokenScope.ReadWrite), StringComparison.Ordinal))
            return "A read-only API token cannot write.";

        return null;
    }
}
