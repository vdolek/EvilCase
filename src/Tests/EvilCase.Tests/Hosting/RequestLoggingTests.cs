using System.Net;
using System.Security.Claims;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Host;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using OpenTelemetry.Trace;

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
        }
    }

    [Test]
    public async Task TheQueryStringReachesNeitherTheLogNorTheSpan()
    {
        using var spans = new SpanCollector();

        await using var host = new EvilCaseHost(configureServices: services =>
        {
            services.Configure<HostFilteringOptions>(static options => options.AllowedHosts = ["localhost"]);
            services.AddLogging(static logging => logging.AddFakeLogging());
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(spans));
        });

        using var client = host.CreateClient();
        using var answered = await client.GetAsync(new Uri("/api/nope?secret=s3cr3t", UriKind.Relative));

        using var foreign = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/nope?secret=s3cr3t", UriKind.Relative));
        foreign.Headers.Host = "other.example.com";
        using var rejected = await client.SendAsync(foreign);

        // A span ends after the client has its response.
        Assert.That(() => spans.Ended, Has.Count.EqualTo(2).After(5000, 20), "a request rejected ahead of the pipeline is traced too");

        var collector = host.Services.GetRequiredService<FakeLogCollector>();
        var records = collector.GetSnapshot();
        var logged = records
            .Select(static record => record.Message)
            .Concat(records.SelectMany(static record => record.StructuredState ?? []).Select(static pair => pair.Value))
            .Concat(records.SelectMany(Scope).Select(static pair => pair.Value?.ToString()));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(records.Select(static record => record.Category), Does.Contain(typeof(RequestLoggingMiddleware).FullName), "the request is logged");
            Assert.That(logged.Where(static text => text?.Contains("s3cr3t", StringComparison.Ordinal) == true), Is.Empty);
            Assert.That(spans.Ended.SelectMany(static span => span.TagObjects).Select(static tag => tag.Value?.ToString()).Where(static text => text?.Contains("s3cr3t", StringComparison.Ordinal) == true), Is.Empty);
        }
    }

    [Test]
    public async Task AControlCharacterFromTheCallerReachesNoLogValue()
    {
        var logger = new FakeLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(static _ => Task.CompletedTask, TimeProvider.System, logger);
        var context = new DefaultHttpContext();
        context.Request.Method = "GET\r\n";
        context.Request.Path = "/api/a\r\n\u2028\u202Eb";
        context.Request.RouteValues["path"] = "c\r\n\u2066d";

        await middleware.Invoke(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(logger.LatestRecord.Message, Does.StartWith("HTTP GET /api/ab responded"), "a caller cannot forge a log line");
            Assert.That(Scope(logger.LatestRecord).ToDictionary(StringComparer.Ordinal)["Path"], Is.EqualTo("cd"), "a route value is stripped too");
        }
    }

    [Test]
    public async Task TheTokenARouteNamesIsNotLoggedAsTheCaller()
    {
        var logger = new FakeLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(static _ => Task.CompletedTask, TimeProvider.System, logger);
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AuthClaims.ApiTokenId, "caller")])) };
        context.Request.Path = "/api/tokens/target";
        context.Request.RouteValues["apiTokenId"] = "target";

        await middleware.Invoke(context);

        var scope = Scope(logger.LatestRecord).ToDictionary(StringComparer.Ordinal);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(scope["ApiTokenId"], Is.EqualTo("caller"));
            Assert.That(scope["TargetApiTokenId"], Is.EqualTo("target"));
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

    private static IEnumerable<KeyValuePair<string, object?>> Scope(FakeLogRecord record)
    {
        return record.Scopes
            .OfType<IEnumerable<KeyValuePair<string, object?>>>()
            .SelectMany(static scope => scope);
    }

    private static LogLevel Level(string path, int statusCode, string? method = null)
    {
        return RequestLoggingMiddleware.Level(method ?? HttpMethods.Get, path, statusCode);
    }
}
