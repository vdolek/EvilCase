using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class HostingOptionsTests
{
    private const string ForwardedProtoHeader = "X-Forwarded-Proto";

    private const string ProxyNetwork = "10.244.0.0/16";

    private const string ForwardedClient = "203.0.113.7";

    private static HttpClient CreateClient(EvilCaseHost host)
    {
        return host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    private static async Task<HttpResponseMessage> GetAsync(HttpClient client, string? forwardedProto = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/some/client/route", UriKind.Relative));

        if (forwardedProto is not null)
            request.Headers.Add(ForwardedProtoHeader, forwardedProto);

        return await client.SendAsync(request);
    }

    private static async Task<HttpContext> SendForwardedFrom(EvilCaseHost host, string remoteAddress)
    {
        return await host.Server.SendAsync(
            context =>
            {
                context.Request.Path = "/health/live";
                context.Connection.RemoteIpAddress = IPAddress.Parse(remoteAddress);
                context.Request.Headers["X-Forwarded-For"] = ForwardedClient;
                context.Request.Headers[ForwardedProtoHeader] = "https";
            });
    }

    [Test]
    public async Task RedirectionOffLeavesAPlainRequestAlone()
    {
        await using var host = new EvilCaseHost(httpsRedirection: false, httpsPort: 443);
        using var client = CreateClient(host);

        using var response = await GetAsync(client);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task RedirectionOnSendsAPlainRequestToHttps()
    {
        await using var host = new EvilCaseHost(httpsRedirection: true, httpsPort: 443);
        using var client = CreateClient(host);

        using var response = await GetAsync(client);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TemporaryRedirect));
            Assert.That(response.Headers.Location?.Scheme, Is.EqualTo("https"));
        }
    }

    [Test]
    public async Task ForwardedSchemeIsHonouredBehindAReverseProxy()
    {
        await using var host = new EvilCaseHost(behindReverseProxy: true, httpsRedirection: true, httpsPort: 443);
        using var client = CreateClient(host);

        using var response = await GetAsync(client, forwardedProto: "https");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "the proxy terminates TLS, so a redirect would bounce a caller that already used HTTPS");
    }

    [Test]
    public async Task ForwardedSchemeIsIgnoredWithoutAReverseProxy()
    {
        await using var host = new EvilCaseHost(behindReverseProxy: false, httpsRedirection: true, httpsPort: 443);
        using var client = CreateClient(host);

        using var response = await GetAsync(client, forwardedProto: "https");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TemporaryRedirect), "nothing is known to sit in front, so the header is a claim any caller can make");
    }

    [Test]
    public async Task ForwardedHeadersAreHonouredFromAKnownProxyNetwork()
    {
        await using var host = new EvilCaseHost(behindReverseProxy: true, knownProxyNetworks: [ProxyNetwork], httpsRedirection: false);

        var context = await SendForwardedFrom(host, "10.244.3.9");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Connection.RemoteIpAddress, Is.EqualTo(IPAddress.Parse(ForwardedClient)));
            Assert.That(context.Request.Scheme, Is.EqualTo("https"));
        }
    }

    [Test]
    public async Task ForwardedHeadersAreIgnoredOutsideTheKnownProxyNetworks()
    {
        await using var host = new EvilCaseHost(behindReverseProxy: true, knownProxyNetworks: [ProxyNetwork], httpsRedirection: false);

        var context = await SendForwardedFrom(host, "192.0.2.4");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Connection.RemoteIpAddress, Is.EqualTo(IPAddress.Parse("192.0.2.4")), "a caller outside the proxy's range must not choose the address its rate limit partition is keyed on");
            Assert.That(context.Request.Scheme, Is.EqualTo("http"));
        }
    }

    [Test]
    public async Task ASingleValueForKnownProxyNetworksStopsTheHost()
    {
        await using var host = new EvilCaseHost(behindReverseProxy: true);
        await using var misconfigured = host.WithWebHostBuilder(static builder => builder.UseSetting("EvilBrains:EvilCase:Hosting:KnownProxyNetworks", ProxyNetwork));

        Assert.That(() => misconfigured.Server, Throws.InstanceOf<InvalidOperationException>(), "a single value binds to no list, and an empty list trusts every address");
    }

    [TestCase("")]
    [TestCase(" ")]
    public async Task AnEmptyKnownProxyNetworkEntryConfiguresNone(string entry)
    {
        await using var host = new EvilCaseHost(behindReverseProxy: true, knownProxyNetworks: [entry], httpsRedirection: false);

        var context = await SendForwardedFrom(host, "192.0.2.4");

        Assert.That(context.Connection.RemoteIpAddress, Is.EqualTo(IPAddress.Parse(ForwardedClient)), "compose passes an unset variable as an empty entry, which must mean no range is configured");
    }

    [TestCase("")]
    [TestCase(" ")]
    public async Task AnEmptySingleValueForKnownProxyNetworksStartsTheHost(string value)
    {
        await using var host = new EvilCaseHost(behindReverseProxy: true);
        await using var configured = host.WithWebHostBuilder(builder => builder.UseSetting("EvilBrains:EvilCase:Hosting:KnownProxyNetworks", value));

        Assert.That(() => configured.Server, Throws.Nothing, "an empty single value configures no range, the same as an unset one");
    }

    [Test]
    public async Task HealthProbesAreNotRedirected()
    {
        await using var host = new EvilCaseHost(httpsRedirection: true, httpsPort: 443);
        using var client = CreateClient(host);

        using var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "a redirect carries no body, so an orchestrator probing over plain HTTP would count it as a failure");
    }
}
