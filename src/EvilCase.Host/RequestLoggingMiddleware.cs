using System.Diagnostics;
using System.Security.Claims;
using EvilBrains.EvilCase.Api.Contract.Logging;
using EvilBrains.EvilCase.Api.Contract.Mcp;
using EvilBrains.EvilCase.Api.Contract.User;
using Microsoft.AspNetCore.Diagnostics;

namespace EvilBrains.EvilCase.Host;

/// <summary>
/// Logs a request once it is answered and adds the caller to its server span.
/// </summary>
internal sealed class RequestLoggingMiddleware(RequestDelegate next, TimeProvider clock, ILogger<RequestLoggingMiddleware> logger)
{
    // A signed-out caller picks the path and the route values; an entry keeps their start only.
    private const int MaxValueLength = 200;

    public static bool IsApplicationCall(PathString path)
    {
        return path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments(McpRoute.Path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// None leaves no entry. A successful upload of client logs is never logged: the next upload would ship that
    /// entry and log again.
    /// </summary>
    public static LogLevel Level(string method, PathString path, int statusCode)
    {
        if (statusCode >= 500)
            return LogLevel.Error;

        if (HttpMethods.IsOptions(method) || !IsApplicationCall(path))
            return LogLevel.None;

        if (statusCode >= 400)
            return LogLevel.Warning;

        return path.StartsWithSegments(ClientLogRoute.Path, StringComparison.OrdinalIgnoreCase) ? LogLevel.None : LogLevel.Information;
    }

    public async Task Invoke(HttpContext context)
    {
        var started = clock.GetTimestamp();

        // Ahead of the pipeline, which rewrites the path of the frontend.
        var path = context.Request.Path;

        // An exception that escapes the exception handler, such as one after the response started, answers 500.
        var statusCode = StatusCodes.Status500InternalServerError;

        try
        {
            await next(context);

            statusCode = context.Response.StatusCode;
        }
        finally
        {
            this.Log(context, path, statusCode, clock.GetElapsedTime(started));
        }
    }

    private void Log(HttpContext context, PathString path, int statusCode, TimeSpan elapsed)
    {
        var request = context.Request;
        var userId = context.User.FindFirstValue(AuthClaims.Subject);

        // The server span takes these tags before the forwarded headers apply and before sign-in.
        var activity = Activity.Current;
        activity?.SetTag("client.address", context.Connection.RemoteIpAddress?.ToString());
        activity?.SetTag("url.scheme", request.Scheme);
        activity?.SetTag("enduser.id", userId);

        // The exception handler clears the endpoint and the route values before it answers.
        var failure = context.Features.Get<IExceptionHandlerFeature>();
        var endpoint = failure?.Endpoint ?? context.GetEndpoint();
        var routeValues = failure?.RouteValues ?? request.RouteValues;
        var route = (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? Cap(path.Value);

        var properties = new Dictionary<string, object?>(StringComparer.Ordinal) { ["UserId"] = userId };

        if (context.User.FindFirstValue(AuthClaims.ApiTokenId) is { } apiTokenId)
        {
            properties["ApiTokenId"] = apiTokenId;
            properties["ApiTokenName"] = context.User.FindFirstValue(AuthClaims.ApiTokenName);
        }

        foreach (var (key, value) in routeValues)
        {
            if (key is "controller" or "action")
                continue;

            var name = char.ToUpperInvariant(key[0]) + key[1..];

            // The token or user a route names is not the caller.
            if (name is "UserId" or "ApiTokenId")
                name = "Target" + name;

            properties[name] = value is string text ? Cap(text) : value;
        }

        using var scope = logger.BeginScope(properties);

        logger.Log(
            Level(request.Method, path, statusCode),
            "HTTP {Method} {Route} responded {StatusCode} in {ElapsedMs} ms",
            request.Method,
            route,
            statusCode,
            (long)elapsed.TotalMilliseconds);
    }

    private static string? Cap(string? value)
    {
        return value is { Length: > MaxValueLength } ? value[..MaxValueLength] : value;
    }
}
