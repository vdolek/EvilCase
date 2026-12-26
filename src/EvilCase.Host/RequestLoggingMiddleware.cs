using System.Diagnostics;
using System.Security.Claims;
using System.Text.RegularExpressions;
using EvilBrains.EvilCase.Api;
using EvilBrains.EvilCase.Api.Contract.Mcp;
using EvilBrains.EvilCase.Api.Contract.User;
using Microsoft.AspNetCore.Diagnostics;

namespace EvilBrains.EvilCase.Host;

/// <summary>
/// Logs a request once it is answered and adds the caller to its server span.
/// </summary>
internal sealed partial class RequestLoggingMiddleware(RequestDelegate next, TimeProvider clock, ILogger<RequestLoggingMiddleware> logger)
{
    // A signed-out caller picks the path and the route values; an entry keeps their start only.
    private const int MaxValueLength = 200;

    public static bool IsApplicationCall(PathString path)
    {
        return path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments(McpRoute.Path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// None leaves no entry.
    /// </summary>
    public static LogLevel Level(string method, PathString path, int statusCode)
    {
        if (statusCode >= 500)
            return LogLevel.Error;

        if (HttpMethods.IsOptions(method) || !IsApplicationCall(path))
            return LogLevel.None;

        return statusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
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
        var targets = context.GetRequestLogValues();

        // A request through a file link is anonymous and acts for the link's user.
        var userId = targets.TryGetValue("UserId", out var linkUserId)
            ? Convert.ToString(linkUserId, CultureInfo.InvariantCulture)
            : context.User.FindFirstValue(AuthClaims.Subject);

        // The server span takes these tags before the forwarded headers apply and before sign-in.
        var activity = Activity.Current;
        activity?.SetTag("client.address", context.Connection.RemoteIpAddress?.ToString());
        activity?.SetTag("url.scheme", request.Scheme);
        activity?.SetTag("enduser.id", userId);

        // The exception handler clears the endpoint and the route values before it answers.
        var failure = context.Features.Get<IExceptionHandlerFeature>();
        var endpoint = failure?.Endpoint ?? context.GetEndpoint();
        var routeValues = failure?.RouteValues ?? request.RouteValues;
        var route = (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? Cap(Printable(path.Value ?? ""));

        var properties = new Dictionary<string, object?>(StringComparer.Ordinal) { ["UserId"] = userId };

        if (context.User.FindFirstValue(AuthClaims.ApiTokenId) is { } apiTokenId)
        {
            activity?.SetTag("evilcase.ApiTokenId", apiTokenId);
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

            properties[name] = value is string text ? Cap(Printable(text)) : value;
        }

        AddTargets(properties, activity, targets);

        using var scope = logger.BeginScope(properties);

        logger.Log(
            Level(request.Method, path, statusCode),
            "HTTP {Method} {Route} responded {StatusCode} in {ElapsedMs} ms",
            Printable(request.Method),
            route,
            statusCode,
            (long)elapsed.TotalMilliseconds);
    }

    private static void AddTargets(Dictionary<string, object?> properties, Activity? activity, IReadOnlyDictionary<string, object> targets)
    {
        foreach (var (name, value) in targets)
        {
            if (string.Equals(name, "UserId", StringComparison.Ordinal))
                continue;

            properties[name] = value;
            activity?.SetTag("evilcase." + name, Convert.ToString(value, CultureInfo.InvariantCulture));
        }
    }

    private static string? Cap(string? value)
    {
        return value is { Length: > MaxValueLength } ? value[..MaxValueLength] : value;
    }

    // A decoded path can hold a line break that would forge a log line.
    private static string Printable(string value)
    {
        return ControlCharacters.Replace(value, "");
    }

    [GeneratedRegex(@"[\p{Cc}\p{Cf}\p{Zl}\p{Zp}]", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex ControlCharacters { get; }
}
