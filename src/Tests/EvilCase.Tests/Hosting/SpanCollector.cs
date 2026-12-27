using System.Collections.Concurrent;
using System.Diagnostics;
using OpenTelemetry;

namespace EvilBrains.EvilCase.Tests.Hosting;

internal sealed class SpanCollector : BaseProcessor<Activity>
{
    public ConcurrentQueue<Activity> Ended { get; } = [];

    public override void OnEnd(Activity data)
    {
        this.Ended.Enqueue(data);
    }
}
