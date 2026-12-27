using System.Diagnostics;
using OpenTelemetry;

namespace EvilBrains.EvilCase.Host;

/// <summary>
/// Names the span of an outgoing request by its method, host and path. Only the path of a published certificate or
/// revocation list is kept: any other path may hold content, as an OCSP request by GET holds a serial number.
/// </summary>
internal sealed class OutgoingRequestSpans : BaseProcessor<Activity>
{
    private const string Masked = "/…";

    private static readonly string[] PublishedFiles = [".crl", ".crt", ".cer"];

    public override void OnEnd(Activity data)
    {
        if (!string.Equals(data.OperationName, "System.Net.Http.HttpRequestOut", StringComparison.Ordinal))
            return;

        var method = data.GetTagItem("http.request.method") as string ?? data.DisplayName;

        if (data.GetTagItem("url.full") is not string url || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            data.SetTag("url.full", value: null);
            data.DisplayName = method;

            return;
        }

        var path = Path(uri);

        data.DisplayName = $"{method} {uri.Host}{path}";

        // Neither user info nor a query string.
        data.SetTag("url.full", $"{uri.Scheme}://{uri.Authority}{path}");
    }

    private static string Path(Uri uri)
    {
        var path = uri.AbsolutePath;

        return string.Equals(path, "/", StringComparison.Ordinal) || PublishedFiles.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            ? path
            : Masked;
    }
}
