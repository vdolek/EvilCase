using System.Collections.Concurrent;
using System.Diagnostics;
using EvilBrains.EvilCase.Host;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class RequestLoggingTests
{
    [Test]
    public void OnlyApplicationCallsAndServerErrorsAreLogged()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Level("/api/cases", StatusCodes.Status200OK), Is.EqualTo(LogLevel.Information));
            Assert.That(Level("/mcp", StatusCodes.Status200OK), Is.EqualTo(LogLevel.Information));
            Assert.That(Level("/api/cases", StatusCodes.Status404NotFound), Is.EqualTo(LogLevel.Warning), "a client error is a warning");
            Assert.That(Level("/api/cases", StatusCodes.Status200OK, HttpMethods.Options), Is.EqualTo(LogLevel.None), "a preflight");
            Assert.That(Level("/apiary/items", StatusCodes.Status200OK), Is.EqualTo(LogLevel.None), "a path matches on segment boundaries");
            Assert.That(Level("/health/ready", StatusCodes.Status200OK), Is.EqualTo(LogLevel.None), "a health probe");
            Assert.That(Level("/health/ready", StatusCodes.Status503ServiceUnavailable), Is.EqualTo(LogLevel.Error), "a server error is logged wherever it happens");
            Assert.That(Level("/api/logs", StatusCodes.Status200OK), Is.EqualTo(LogLevel.None), "a logged upload would ship itself with the next upload");
            Assert.That(Level("/api/logs", StatusCodes.Status400BadRequest), Is.EqualTo(LogLevel.Warning), "a rejected batch is dropped, so logging it settles");
        }
    }

    [Test]
    public async Task TheQueryStringReachesNeitherTheLogNorTheSpan()
    {
        var path = $"/api/{Guid.NewGuid()}";
        var spans = new ConcurrentQueue<Activity>();

        using var listener = new ActivityListener();
        listener.ShouldListenTo = static source => string.Equals(source.Name, "Microsoft.AspNetCore", StringComparison.Ordinal);
        listener.Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded;
        listener.ActivityStopped = spans.Enqueue;
        ActivitySource.AddActivityListener(listener);

        await using var host = new EvilCaseHost(configureServices: static services => services.AddLogging(static logging => logging.AddFakeLogging()));
        using var client = host.CreateClient();
        using var response = await client.GetAsync(new Uri($"{path}?secret=s3cr3t", UriKind.Relative));

        // The span stops after the client has its response.
        Assert.That(() => spans.Any(span => string.Equals(span.GetTagItem("url.path") as string, path, StringComparison.Ordinal)), Is.True.After(5000, 20));

        var span = spans.Single(span => string.Equals(span.GetTagItem("url.path") as string, path, StringComparison.Ordinal));
        var collector = host.Services.GetRequiredService<FakeLogCollector>();
        var records = collector.GetSnapshot();
        var logged = records
            .Select(static record => record.Message)
            .Concat(records.SelectMany(static record => record.StructuredState ?? []).Select(static pair => pair.Value))
            .Concat(records.SelectMany(static record => record.Scopes).OfType<IEnumerable<KeyValuePair<string, object?>>>().SelectMany(static scope => scope).Select(static pair => pair.Value?.ToString()));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(records.Select(static record => record.Category), Does.Contain(typeof(RequestLoggingMiddleware).FullName), "the request is logged");
            Assert.That(logged.Where(static text => text?.Contains("s3cr3t", StringComparison.Ordinal) == true), Is.Empty);
            Assert.That(span.TagObjects.Select(static tag => tag.Value?.ToString()).Where(static text => text?.Contains("s3cr3t", StringComparison.Ordinal) == true), Is.Empty);
        }
    }

    [Test]
    public async Task NoConfigurationOpensTheCategoriesThatLogAFileLink()
    {
        await using var host = new EvilCaseHost(configureServices: static services => services.AddLogging(static logging => logging
            .AddFakeLogging()
            .AddConfiguration(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    ["LogLevel:ModelContextProtocol.Server"] = "Trace",
                    ["Fake:LogLevel:Default"] = "Trace",
                    ["Console:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics"] = "Trace",
                })
                .Build())));

        var factory = host.Services.GetRequiredService<ILoggerFactory>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factory.CreateLogger("Microsoft.AspNetCore.Hosting.Diagnostics").IsEnabled(LogLevel.Information), Is.False);
            Assert.That(factory.CreateLogger("ModelContextProtocol.Server.McpServer").IsEnabled(LogLevel.Information), Is.False);
        }
    }

    private static LogLevel Level(string path, int statusCode, string? method = null)
    {
        return RequestLoggingMiddleware.Level(method ?? HttpMethods.Get, path, statusCode);
    }
}
