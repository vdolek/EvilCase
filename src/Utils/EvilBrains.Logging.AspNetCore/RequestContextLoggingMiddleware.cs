using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EvilBrains.Logging.AspNetCore;

internal sealed class RequestContextLoggingMiddleware(RequestDelegate next, ILogger<RequestContextLoggingMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        using (logger.BeginScope(RequestContextIdentifiers.Read(context)))
            await next(context);
    }
}
