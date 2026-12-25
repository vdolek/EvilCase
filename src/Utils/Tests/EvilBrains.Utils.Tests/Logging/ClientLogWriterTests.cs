using EvilBrains.Logging.AspNetCore;
using EvilBrains.Logging.Contract;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace EvilBrains.Utils.Tests.Logging;

public class ClientLogWriterTests
{
    private ServiceProvider services = null!;

    private ILogger logger = null!;

    private ClientLogWriter writer = null!;

    [SetUp]
    public void SetUp()
    {
        this.services = new ServiceCollection()
            .AddLogging(static logging => logging.SetMinimumLevel(LogLevel.Trace).AddFakeLogging())
            .BuildServiceProvider();

        this.logger = this.services.GetRequiredService<ILoggerFactory>().CreateLogger("Test.Client");
        this.writer = new ClientLogWriter(this.logger);
    }

    [TearDown]
    public async Task TearDown()
    {
        await this.services.DisposeAsync();
    }

    [Test]
    public async Task ReferencedPropertyIsBound()
    {
        var record = await this.Write(Entry("Case {CaseId} not found", new Dictionary<string, string>(StringComparer.Ordinal) { ["CaseId"] = "42" }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(record, "CaseId"), Is.EqualTo("42"));
            Assert.That(record.Message, Does.Contain("42"));
        }
    }

    [Test]
    public async Task UnreferencedPropertyIsDropped()
    {
        var record = await this.Write(Entry("Nothing to bind", new Dictionary<string, string>(StringComparer.Ordinal) { ["CaseId"] = "42" }));

        Assert.That(Value(record, "CaseId"), Is.Null);
    }

    [Test]
    public async Task ReservedPropertyIsNotBound()
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [RequestContextPropertyNames.RequestId] = "spoofed",
            ["RequestId"] = "spoofed",
            ["SourceContext"] = "spoofed",
        };

        var record = await this.Write(Entry($"{{{RequestContextPropertyNames.RequestId}}} {{RequestId}} {{SourceContext}}", properties));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(record, RequestContextPropertyNames.RequestId), Is.Null);
            Assert.That(Value(record, "RequestId"), Is.Null);
            Assert.That(Value(record, "SourceContext"), Is.Null);
        }
    }

    [Test]
    public async Task AppSourceIsClientAndCannotBeSpoofed()
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal) { [AppSource.PropertyName] = "Server" };

        var record = await this.Write(Entry($"{{{AppSource.PropertyName}}}", properties));

        Assert.That(Value(record, AppSource.PropertyName), Is.EqualTo(AppSource.Client));
    }

    [Test]
    public async Task EntryIdentifiersWinOverTheUpload()
    {
        var requestId = Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture);

        var record = await this.Write(Entry("Belongs to a request", properties: null) with { RequestId = requestId, CorrelationId = "not a guid" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(record, RequestContextPropertyNames.RequestId), Is.EqualTo(requestId));
            Assert.That(Value(record, RequestContextPropertyNames.CorrelationId), Is.Null);
        }
    }

    [Test]
    public async Task EntryWithoutIdentifiersTakesThoseOfTheUpload()
    {
        var sessionId = Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture);
        var upload = new DefaultHttpContext();
        upload.Request.Headers[RequestContextHeaderNames.SessionId] = sessionId;

        var record = await this.Write(Entry("Outside a request", properties: null), upload);

        Assert.That(Value(record, RequestContextPropertyNames.SessionId), Is.EqualTo(sessionId));
    }

    [Test]
    public async Task ScopesOfTheUploadDoNotReachTheEntry()
    {
        using var scope = this.logger.BeginScope(new Dictionary<string, object?>(StringComparer.Ordinal) { ["RequestPath"] = "/api/logs" });

        var record = await this.Write(Entry("{RequestPath}", new Dictionary<string, string>(StringComparer.Ordinal) { ["RequestPath"] = "/api/cases" }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.Scopes, Is.Empty, "a scope property would stand beside the entry's own of the same name");
            Assert.That(Value(record, "RequestPath"), Is.EqualTo("/api/cases"));
        }
    }

    /// <summary>
    /// The endpoint is anonymous and model validation covers properties, never collection elements.
    /// </summary>
    [Test]
    public async Task NullEntryIsSkipped()
    {
        await this.writer.Write(new ClientLogBatch { Entries = [null!, Entry("second", properties: null)] }, new DefaultHttpContext());

        Assert.That(this.Collected().Message, Is.EqualTo("second"));
    }

    [Test]
    public async Task EscapedBracesAndHolesWithAFormatRender()
    {
        var record = await this.Write(Entry("{{x}} {@Foo,5:l} { y", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = "bar" }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.Message, Is.EqualTo("{x} bar { y"));
            Assert.That(Value(record, "Foo"), Is.EqualTo("bar"));
        }
    }

    [Test]
    public async Task OverflowingAlignmentDoesNotThrow()
    {
        var record = await this.Write(Entry("{Foo,-2147483648}", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = "bar" }));

        Assert.That(record.Message, Does.Contain("Foo"));
    }

    [Test]
    public async Task WideAlignmentIsNotBound()
    {
        var record = await this.Write(Entry("{Foo,100000}", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = "bar" }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(record, "Foo"), Is.Null);
            Assert.That(record.Message, Has.Length.LessThan(100));
        }
    }

    [Test]
    public async Task RepeatedHoleLogsTheRawText()
    {
        var record = await this.Write(Entry("{Foo} {Foo} {{Foo}}", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = "bar" }));

        Assert.That(record.Message, Is.EqualTo("{Foo} {Foo} {{Foo}}"));
    }

    [Test]
    public async Task WideAlignmentOfABoundNameLogsTheRawText()
    {
        var record = await this.Write(Entry("{Foo,100000}{Foo}", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = "bar" }));

        Assert.That(record.Message, Is.EqualTo("{Foo,100000}{Foo}"));
    }

    [Test]
    public async Task HoleOfAServerPropertyLogsTheRawText()
    {
        var record = await this.Write(Entry("{ClientTimestamp,1000000000}{ClientUrl}{ClientUrl}", properties: null) with { Url = "https://host/cases" });

        Assert.That(record.Message, Is.EqualTo("{ClientTimestamp,1000000000}{ClientUrl}{ClientUrl}"));
    }

    [Test]
    public async Task HoleOfAReservedNameLogsTheRawText()
    {
        var record = await this.Write(Entry("{Foo} {AppSource}", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = "bar" }));

        Assert.That(record.Message, Is.EqualTo("{Foo} {AppSource}"));
    }

    [Test]
    public async Task ControlCharactersAreStripped()
    {
        var record = await this.Write(Entry("{Foo}", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = "first\n[ERR] forged" }));

        Assert.That(Value(record, "Foo"), Is.EqualTo("first[ERR] forged"));
    }

    [Test]
    public async Task NullPropertyValueIsBoundAsNull()
    {
        var record = await this.Write(Entry("{Foo}", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = null! }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.StructuredState?.Any(static x => string.Equals(x.Key, "Foo", StringComparison.Ordinal)), Is.True, "model validation never reaches dictionary values");
            Assert.That(record.Message, Is.EqualTo("null"), "model validation never reaches dictionary values");
        }
    }

    [Test]
    public async Task ControlCharactersAreStrippedFromTheExceptionText()
    {
        var record = await this.Write(Entry("Something failed", properties: null) with { Exception = "boom\n[FTL] forged" });

        Assert.That(record.Exception?.Message, Is.EqualTo("boom[FTL] forged"));
    }

    [Test]
    public async Task TruncationKeepsSurrogatePairsIntact()
    {
        var value = new string('a', ClientLogEntry.PropertyValueMaxLength - 1) + "😀";

        var record = await this.Write(Entry("{Foo}", new Dictionary<string, string>(StringComparer.Ordinal) { ["Foo"] = value }));

        var bound = Value(record, "Foo") ?? "";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bound, Has.Length.EqualTo(ClientLogEntry.PropertyValueMaxLength - 1));
            Assert.That(bound.Any(char.IsSurrogate), Is.False, "a lone surrogate is what the cut must never leave");
        }
    }

    [Test]
    public async Task MoreHolesThanThePropertyLimitLogTheRawText()
    {
        var names = Enumerable.Range(0, ClientLogEntry.MaxProperties + 4).Select(static x => "P" + x.ToString(CultureInfo.InvariantCulture)).ToList();
        var template = string.Concat(names.Select(static x => "{" + x + "}"));
        var properties = names.ToDictionary(static x => x, static _ => "value", StringComparer.Ordinal);

        var record = await this.Write(Entry(template, properties));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.StructuredState?.Count(static x => x.Key.StartsWith('P', StringComparison.Ordinal)), Is.Zero);
            Assert.That(record.Message, Is.EqualTo(template));
        }
    }

    [Test]
    public async Task EventUsesServerClock()
    {
        var clientTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var record = await this.Write(Entry("Stale clock", properties: null) with { Timestamp = clientTime });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.Timestamp.Year, Is.GreaterThan(2000));
            Assert.That(Value(record, "ClientTimestamp"), Does.Contain("2000"));
        }
    }

    [Test]
    public async Task ClientUrlKeepsOnlyThePath()
    {
        var record = await this.Write(Entry("On a page", properties: null) with { Url = "https://host/cases?q=Jan%20Nov%C3%A1k&status=all#top" });

        Assert.That(Value(record, "ClientUrl"), Is.EqualTo("https://host/cases"));
    }

    private static ClientLogEntry Entry(string messageTemplate, IReadOnlyDictionary<string, string>? properties)
    {
        return new()
        {
            Timestamp = DateTimeOffset.Now,
            Level = ClientLogLevel.Warning,
            MessageTemplate = messageTemplate,
            Properties = properties,
        };
    }

    private static string? Value(FakeLogRecord record, string name)
    {
        return record.GetStructuredStateValue(name);
    }

    private async Task<FakeLogRecord> Write(ClientLogEntry entry, HttpContext? upload = null)
    {
        await this.writer.Write(new ClientLogBatch { Entries = [entry] }, upload ?? new DefaultHttpContext());

        return this.Collected();
    }

    private FakeLogRecord Collected()
    {
        var collector = this.services.GetRequiredService<FakeLogCollector>();

        return collector.GetSnapshot().Single();
    }
}
