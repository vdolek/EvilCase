using System.Diagnostics;
using OpenTelemetry;

namespace EvilBrains.EvilCase.Host;

/// <summary>
/// The secret of a file link and search text travel in the query string. Not a middleware: a request host filtering
/// rejects never reaches one.
/// </summary>
internal sealed class QueryStringRedaction : BaseProcessor<Activity>
{
    public override void OnEnd(Activity data)
    {
        data.SetTag("url.query", value: null);
    }
}
