using EvilBrains.Logging.AspNetCore;
using EvilBrains.Logging.Contract;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace EvilBrains.Utils.Tests.Logging;

public class RequestContextLoggingMiddlewareTests
{
    [Test]
    public async Task EveryEventOfTheRequestCarriesAllFourIdentifiers()
    {
        var context = new DefaultHttpContext();
        var requestId = Set(context, RequestContextHeaderNames.RequestId);
        var correlationId = Set(context, RequestContextHeaderNames.CorrelationId);
        var sessionId = Set(context, RequestContextHeaderNames.SessionId);
        var machineId = Set(context, RequestContextHeaderNames.MachineId);

        var identifiers = await IdentifiersDuringRequest(context);

        Assert.That(
            identifiers,
            Is.EquivalentTo(new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [RequestContextPropertyNames.RequestId] = requestId,
                [RequestContextPropertyNames.CorrelationId] = correlationId,
                [RequestContextPropertyNames.SessionId] = sessionId,
                [RequestContextPropertyNames.MachineId] = machineId,
            }));
    }

    [Test]
    public async Task MalformedAndRepeatedHeadersAreRejected()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[RequestContextHeaderNames.SessionId] = "not a guid";
        context.Request.Headers[RequestContextHeaderNames.MachineId] = new string[] { Guid.NewGuid().ToString(), Guid.NewGuid().ToString() };

        Assert.That(await IdentifiersDuringRequest(context), Is.Empty);
    }

    private static string Set(HttpContext context, string headerName)
    {
        var id = Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture);
        context.Request.Headers[headerName] = id;

        return id;
    }

    private static async Task<IReadOnlyList<KeyValuePair<string, object?>>> IdentifiersDuringRequest(HttpContext context)
    {
        var logger = new FakeLogger<RequestContextLoggingMiddleware>();
        var middleware = new RequestContextLoggingMiddleware(
            async _ =>
            {
                await Task.Yield();
                logger.LogInformation("Inside");
            },
            logger);

        await middleware.Invoke(context);

        return
        [
            .. logger.LatestRecord.Scopes
                .OfType<IEnumerable<KeyValuePair<string, object?>>>()
                .SelectMany(static x => x),
        ];
    }
}
