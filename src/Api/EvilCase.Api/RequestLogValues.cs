using Microsoft.AspNetCore.Http;

namespace EvilBrains.EvilCase.Api;

/// <summary>
/// What a request acts on and its route does not show, added to its log entry and span. Identifiers only, never content.
/// </summary>
public static class RequestLogValues
{
    private static readonly object Key = new();

    public static void SetRequestLogValue(this HttpContext context, string name, object value)
    {
        context.Items.TryAdd(Key, new Dictionary<string, object>(StringComparer.Ordinal));

        var values = (Dictionary<string, object>)context.Items[Key]!;
        values[name] = value;
    }

    public static IReadOnlyDictionary<string, object> GetRequestLogValues(this HttpContext context)
    {
        return context.Items[Key] as Dictionary<string, object> ?? [];
    }
}
