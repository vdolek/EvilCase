using System.Collections.Frozen;
using EvilBrains.Logging.Contract;

namespace EvilBrains.Logging.AspNetCore;

/// <summary>
/// Property names the writer attaches itself, and the server's own <c>RequestId</c> and <c>SourceContext</c>; a browser
/// entry must never carry them. The names of the request logging are not listed: the browser logs its own HTTP calls
/// under the same ones.
/// </summary>
internal static class ReservedLogPropertyNames
{
    private static readonly FrozenSet<string> Names = FrozenSet.Create(
        StringComparer.Ordinal,
        "SourceContext",
        AppSource.PropertyName,
        RequestContextPropertyNames.RequestId,
        RequestContextPropertyNames.CorrelationId,
        RequestContextPropertyNames.SessionId,
        RequestContextPropertyNames.MachineId,
        "RequestId",
        "ClientTimestamp",
        "ClientCategory",
        "ClientUrl",
        "ClientMessage");

    public static bool Contains(string name)
    {
        return Names.Contains(name);
    }
}
