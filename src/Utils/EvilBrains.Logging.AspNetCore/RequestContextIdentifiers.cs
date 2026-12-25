using EvilBrains.Logging.Contract;
using Microsoft.AspNetCore.Http;

namespace EvilBrains.Logging.AspNetCore;

/// <summary>
/// The identifiers the caller sent. Untrusted: a repeated or malformed header is dropped, never logged as received.
/// </summary>
internal static class RequestContextIdentifiers
{
    private static readonly (string HeaderName, string PropertyName)[] Names =
    [
        (RequestContextHeaderNames.RequestId, RequestContextPropertyNames.RequestId),
        (RequestContextHeaderNames.CorrelationId, RequestContextPropertyNames.CorrelationId),
        (RequestContextHeaderNames.SessionId, RequestContextPropertyNames.SessionId),
        (RequestContextHeaderNames.MachineId, RequestContextPropertyNames.MachineId),
    ];

    public static Dictionary<string, object?> Read(HttpContext context)
    {
        var identifiers = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var (headerName, propertyName) in Names)
        {
            if (context.Request.Headers.TryGetValue(headerName, out var values) && values.Count == 1 && Guid.TryParse(values[0], out var id))
                identifiers[propertyName] = id.ToString("D", CultureInfo.InvariantCulture);
        }

        return identifiers;
    }
}
