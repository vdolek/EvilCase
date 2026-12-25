using Microsoft.AspNetCore.Builder;

namespace EvilBrains.Logging.AspNetCore;

public static class RequestContextLoggingApplicationBuilderExtensions
{
    /// <summary>
    /// Runs first in the pipeline, so every event of the request carries the caller's identifiers.
    /// </summary>
    public static IApplicationBuilder UseRequestContextLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RequestContextLoggingMiddleware>();
    }
}
