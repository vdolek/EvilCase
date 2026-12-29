using System.Text.Json;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class ErrorReportLibraryTests
{
    // Calls the named function of the module with the arguments of the JSON array.
    private const string Script = """
        const module = await import(process.argv[1]);
        const [name, args] = JSON.parse(process.argv[2]);
        console.log(JSON.stringify(module[name](...args) ?? null));
        """;

    private ServedLibrary library = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        this.library = new ServedLibrary("/js/error-report.js");
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        this.library.Dispose();
    }

    [TestCase("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01", "\"4bf92f3577b34da6a3ce929d0e0e4736\"")]
    [TestCase("4bf92f3577b34da6a3ce929d0e0e4736", "\"4bf92f3577b34da6a3ce929d0e0e4736\"")]
    [TestCase("0HMVD9P7J3Q1K:00000001", "null")]
    public async Task TheTraceIdIsTheTraceOfTheProblem(string traceId, string expected)
    {
        Assert.That(await this.Call("traceIdOf", new { traceId }), Is.EqualTo(expected));
    }

    [TestCase("https://evil.test/api/cases/128?take=20#top", "\"/api/cases/128\"")]
    [TestCase("https://evil.test/js/files.js", "null")]
    [TestCase("https://elsewhere.test/api/cases", "null")]
    public async Task OnlyARequestOfTheApiIsNamedByItsPathAlone(string url, string expected)
    {
        Assert.That(await this.Call("apiPath", url, "https://evil.test/"), Is.EqualTo(expected), "a query string never reaches the details");
    }

    [TestCase("at f (https://evil.test/js/a.js?v=Novak:10:5)", true, "at f (https://evil.test/js/a.js:10:5)")]
    [TestCase("at https://evil.test/cases?search=Novak#top:1:2", true, "at https://evil.test/cases:1:2")]
    [TestCase("GET api/cases?search=(O'Novak) failed", false, "GET api/cases failed")]
    [TestCase("https://evil.test/a(1).pdf?token=abc", false, "https://evil.test/a(1).pdf")]
    [TestCase("/x?at=10:30:00", false, "/x")]
    [TestCase("What happened? Nothing.", false, "What happened? Nothing.")]
    public async Task NoAddressInTheDetailsCarriesParameters(string text, bool stack, string expected)
    {
        Assert.That(JsonSerializer.Deserialize<string>(await this.Call("withoutParameters", text, stack)), Is.EqualTo(expected));
    }

    [TestCase(499, "application/problem+json", "false")]
    [TestCase(500, "application/problem+json", "true")]
    [TestCase(599, null, "true")]
    [TestCase(502, "application/problem+json; charset=utf-8", "false")]
    [TestCase(502, "text/html", "true")]
    [TestCase(502, null, "true")]
    public async Task OnlyAnUnexpectedServerErrorOpensTheDialog(int status, string? contentType, string expected)
    {
        Assert.That(await this.Call("isUnexpected", status, contentType), Is.EqualTo(expected));
    }

    [TestCase("Failed to fetch", "true")]
    [TestCase("Failed to fetch dynamically imported module: https://evil.test/js/x.js", "true")]
    [TestCase("ResizeObserver loop completed with undelivered notifications.", "true")]
    [TestCase("Script error.", "true")]
    [TestCase("x is not a function", "false")]
    [TestCase("System.ArgumentException: There is no tracked object with id '5'. Perhaps the DotNetObjectReference instance was already disposed.", "true")]
    [TestCase("System.Threading.Tasks.TaskCanceledException: A task was canceled.", "true")]
    [TestCase("Error: System.OperationCanceledException: The operation was canceled.", "true")]
    [TestCase("System.InvalidOperationException: broken", "false")]
    public async Task OnlyAnExpectedFailureLeavesTheDialogClosed(string message, string expected)
    {
        Assert.That(await this.Call("isIgnored", null, message), Is.EqualTo(expected));
    }

    [TestCase(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36",
        "\"Chrome 143, Windows\"")]
    [TestCase(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0",
        "\"Edge 143, Windows\"")]
    [TestCase(
        "Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1",
        "\"Safari 18, iOS\"")]
    [TestCase("Mozilla/5.0 (X11; Linux x86_64; rv:145.0) Gecko/20100101 Firefox/145.0", "\"Firefox 145, Linux\"")]
    [TestCase("curl/8.0", "\"curl/8.0\"")]
    public async Task TheBrowserIsNamedByItsUserAgent(string userAgent, string expected)
    {
        Assert.That(await this.Call("browserName", userAgent), Is.EqualTo(expected));
    }

    [Test]
    public async Task TheCopiedTextLeavesOutUnknownRowsAndEndsWithTheStack()
    {
        var report = new
        {
            kind = "browser",
            error = "TypeError: x is not a function",
            page = "/cases",
            time = "27. 12. 2026 23:04:12",
            browser = "Chrome 143, Windows",
            stack = "at f",
        };

        const string expected = "Chyba: TypeError: x is not a function\\nStránka: /cases\\nČas: 27. 12. 2026 23:04:12\\nProhlížeč: Chrome 143, Windows\\n\\nat f";

        Assert.That(JsonSerializer.Deserialize<string>(await this.Call("reportText", report)), Is.EqualTo(expected.Replace("\\n", "\n", StringComparison.Ordinal)));
    }

    private async Task<string> Call(string name, params object?[] args)
    {
        var output = await this.library.Run(Script, JsonSerializer.Serialize(new object[] { name, args }));

        return output.Trim();
    }
}
