using System.Net;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Links;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute.ExceptionExtensions;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class SecurityHeadersTests
{
    private const string ScriptOpenTag = "<script>";

    private const string ScriptCloseTag = "</script>";

    private const string AppPolicy =
        "default-src 'none'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' blob:; "
            + "media-src 'self' blob:; font-src 'self'; connect-src 'self'; manifest-src 'self'; worker-src 'self'; "
            + "base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    private const string FilePolicy = "sandbox; frame-ancestors 'none'";

    private const string Permissions =
        "accelerometer=(), camera=(), display-capture=(), geolocation=(), gyroscope=(), hid=(), idle-detection=(), "
            + "local-fonts=(), magnetometer=(), microphone=(), midi=(), payment=(), screen-wake-lock=(), serial=(), "
            + "usb=(), xr-spatial-tracking=()";

    private EvilCaseHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        var links = Substitute.For<IFileLinkWriter>();
        links.ConsumeFileLink(Arg.Any<string>(), Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("broken"));

        this.host = new EvilCaseHost(configureServices: services => services.AddSingleton(links));
        this.client = this.host.CreateClient();
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        this.client.Dispose();
        this.host.Dispose();
    }

    [TestCase("/some/client/route", HttpStatusCode.OK, AppPolicy)]
    [TestCase("/favicon.svg", HttpStatusCode.OK, AppPolicy)]
    [TestCase("/api/cases", HttpStatusCode.Unauthorized, AppPolicy)]
    [TestCase("/api/no-such-endpoint", HttpStatusCode.NotFound, AppPolicy)]
    [TestCase(FileLinkRoute.Path + "?secret=s3cr3t", HttpStatusCode.InternalServerError, FilePolicy)]
    public async Task EveryResponseCarriesTheSecurityHeaders(string path, HttpStatusCode status, string policy)
    {
        using var response = await this.client.GetAsync(new Uri(path, UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(status));
            Assert.That(Header(response, "Content-Security-Policy"), Is.EqualTo(policy));
            Assert.That(Header(response, "X-Content-Type-Options"), Is.EqualTo("nosniff"));
            Assert.That(Header(response, "X-Frame-Options"), Is.EqualTo("DENY"));
            Assert.That(Header(response, "X-Robots-Tag"), Is.EqualTo("noindex, nofollow"));
            Assert.That(Header(response, "Referrer-Policy"), Is.EqualTo("no-referrer"));
            Assert.That(Header(response, "Cross-Origin-Opener-Policy"), Is.EqualTo("same-origin"));
            Assert.That(Header(response, "Cross-Origin-Resource-Policy"), Is.EqualTo("same-origin"));
            Assert.That(Header(response, "Permissions-Policy"), Is.EqualTo(Permissions));
        }
    }

    [Test]
    public async Task NoRobotsFileKeepsACrawlerFromReadingTheHeader()
    {
        using var response = await this.client.GetAsync(new Uri("/robots.txt", UriKind.Relative));

        Assert.That((int)response.StatusCode, Is.InRange(400, 499), "a disallowed page is never read, so its noindex header is not seen");
    }

    [Test]
    public async Task TransportSecurityIsLeftToTheReverseProxy()
    {
        using var caller = this.host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://evilcase.example") });

        using var response = await caller.GetAsync(new Uri("/some/client/route", UriKind.Relative));

        Assert.That(Header(response, "Strict-Transport-Security"), Is.Null, "the reverse proxy alone sends it");
    }

    [Test]
    public async Task TheAppCarriesNoInlineScriptAndThePolicyNoHash()
    {
        using var response = await this.client.GetAsync(new Uri("/some/client/route", UriKind.Relative));

        var html = await response.Content.ReadAsStringAsync();
        var policy = Header(response, "Content-Security-Policy");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(InlineScripts(html), Is.Empty, "an inline script the policy carries no hash for is blocked in the browser");
            Assert.That(policy, Does.Not.Contain("'sha256-"), "the policy allows a script no page carries");
        }
    }

    private static string? Header(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;
    }

    /// <summary>
    /// Scripts with a source carry attributes, so the bare opening tag is what separates the two kinds.
    /// </summary>
    private static List<string> InlineScripts(string html)
    {
        var scripts = new List<string>();
        var index = 0;

        while (true)
        {
            var open = html.IndexOf(ScriptOpenTag, index, StringComparison.Ordinal);
            if (open < 0)
                return scripts;

            var start = open + ScriptOpenTag.Length;
            var close = html.IndexOf(ScriptCloseTag, start, StringComparison.Ordinal);
            if (close < 0)
                return scripts;

            scripts.Add(html[start..close]);
            index = close + ScriptCloseTag.Length;
        }
    }
}
