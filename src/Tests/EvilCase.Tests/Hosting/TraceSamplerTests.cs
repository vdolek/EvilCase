using System.Diagnostics;
using EvilBrains.EvilCase.Host;
using OpenTelemetry.Trace;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class TraceSamplerTests
{
    private static readonly ActivityContext Parent = new(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);

    private static readonly ActivityContext Unsampled = new(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.None, traceState: null, isRemote: true);

    [Test]
    public void OnlyApplicationCallsRunsAndWhatTheyCallAreTraced()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Decide(default, ActivityKind.Server, "/api/cases"), Is.EqualTo(SamplingDecision.RecordAndSample));
            Assert.That(Decide(default, ActivityKind.Server, "/mcp"), Is.EqualTo(SamplingDecision.RecordAndSample));
            Assert.That(Decide(default, ActivityKind.Server, "/api/logs"), Is.EqualTo(SamplingDecision.Drop), "the client log upload is not traced");
            Assert.That(Decide(default, ActivityKind.Server, "/_framework/blazor.webassembly.js"), Is.EqualTo(SamplingDecision.Drop), "a static file is not traced");
            Assert.That(Decide(default, ActivityKind.Server, "/health/live"), Is.EqualTo(SamplingDecision.Drop), "a probe is not traced");
            Assert.That(Decide(default, ActivityKind.Internal, path: null), Is.EqualTo(SamplingDecision.RecordAndSample), "a background run starts a trace");
            Assert.That(Decide(default, ActivityKind.Client, path: null), Is.EqualTo(SamplingDecision.Drop), "a query outside a request or a run is not traced");
            Assert.That(Decide(Parent, ActivityKind.Client, path: null), Is.EqualTo(SamplingDecision.RecordAndSample));
            Assert.That(Decide(Unsampled, ActivityKind.Server, "/api/cases"), Is.EqualTo(SamplingDecision.RecordAndSample), "a caller does not switch the trace off");
        }
    }

    private static SamplingDecision Decide(ActivityContext parent, ActivityKind kind, string? path)
    {
        var tags = path is null ? null : new[] { new KeyValuePair<string, object?>("url.path", path) };
        var parameters = new SamplingParameters(parent, ActivityTraceId.CreateRandom(), "span", kind, tags);

        return new TraceSampler().ShouldSample(parameters).Decision;
    }
}
