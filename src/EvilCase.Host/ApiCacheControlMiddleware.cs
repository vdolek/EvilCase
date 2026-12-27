namespace EvilBrains.EvilCase.Host;

/// <summary>
/// Keeps every answer under <c>/api</c>, an error included, out of every cache.
/// </summary>
internal sealed class ApiCacheControlMiddleware(RequestDelegate next)
{
    private const string NoStore = "no-store";

    private static readonly Func<object, Task> WriteHeader = static state =>
    {
        var headers = ((HttpResponse)state).Headers;

        // An endpoint that already forbids storing keeps its own wording.
        if (!headers.CacheControl.ToString().Contains(NoStore, StringComparison.OrdinalIgnoreCase))
            headers.CacheControl = NoStore;

        return Task.CompletedTask;
    };

    public async Task Invoke(HttpContext context)
    {
        // When the response starts: the exception handler clears the headers set on the way in.
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            context.Response.OnStarting(WriteHeader, context.Response);

        await next(context);
    }
}
