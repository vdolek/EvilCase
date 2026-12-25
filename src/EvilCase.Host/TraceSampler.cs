using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Logging;
using OpenTelemetry.Trace;

namespace EvilBrains.EvilCase.Host;

/// <summary>
/// Keeps the server spans of <c>/api/**</c> and <c>/mcp</c> except the client log upload, our own spans and what runs
/// inside them; ASP.NET Core sets <c>url.path</c> before sampling.
/// </summary>
internal sealed class TraceSampler : Sampler
{
    // A caller's traceparent must not switch the trace off.
    private readonly ParentBasedSampler inner = new(new AlwaysOnSampler(), remoteParentNotSampled: new AlwaysOnSampler());

    public override SamplingResult ShouldSample(in SamplingParameters samplingParameters)
    {
        // A query or call outside a request or a run, such as the removal of expired file links.
        if (samplingParameters.ParentContext.TraceId == default && samplingParameters.Kind == ActivityKind.Client)
            return new SamplingResult(SamplingDecision.Drop);

        foreach (var tag in samplingParameters.Tags ?? [])
        {
            if (string.Equals(tag.Key, "url.path", StringComparison.Ordinal)
                && tag.Value is string value
                && new PathString(value) is var path
                && (!RequestLoggingMiddleware.IsApplicationCall(path) || path.StartsWithSegments(ClientLogRoute.Path, StringComparison.OrdinalIgnoreCase)))
            {
                return new SamplingResult(SamplingDecision.Drop);
            }
        }

        return this.inner.ShouldSample(samplingParameters);
    }
}
