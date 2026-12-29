using System.Net;
using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Tests.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Hosting;

/// <summary>
/// Asserted against the raw <c>Set-Cookie</c> header: the handler's cookie container would drop a Secure
/// cookie over the test server's plain-HTTP loopback.
/// </summary>
public class RefreshCookieTests
{
    private const string DeviceCookie = "__Host-evilcase-device";

    private readonly FakeKnownDeviceStore devices = new();

    private readonly FakeRefreshTokenStore tokens = new(TimeProvider.System);

    private EvilCaseHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        var users = new FakeUserStore();

        users.SeedUser(
            new()
            {
                TenantId = Guid.CreateVersion7(),
                Email = AuthTestHarness.Email,
                Role = UserRole.User,
            },
            AuthTestHarness.PasswordHash);

        this.host = new EvilCaseHost(
            rateLimiter: false,
            configureServices: services =>
            {
                services.AddSingleton(Substitute.For<IDbSession>());
                services.AddSingleton<IUserStore>(users);
                services.AddSingleton<IRefreshTokenStore>(this.tokens);
                services.AddSingleton<IKnownDeviceStore>(this.devices);
                services.AddSingleton<ILoginLockout>(new FakeLoginLockout());
            });

        this.client = this.host.CreateClient();
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        this.client.Dispose();
        this.host.Dispose();
    }

    [Test]
    public async Task SigningInReturnsNoTokenInTheBodyAndBothTokensInCookies()
    {
        using var response = await this.SignIn(AuthTestHarness.Password);

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        var cookie = RefreshCookieOf(response);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body?.ExpiresAt, Is.GreaterThan(DateTime.UtcNow));
            Assert.That(body?.Email, Is.EqualTo(AuthTestHarness.Email));
            Assert.That(cookie, Does.Contain("httponly").IgnoreCase);
            Assert.That(cookie, Does.Contain("secure").IgnoreCase);
            Assert.That(cookie, Does.Contain("samesite=strict").IgnoreCase);
            Assert.That(cookie, Does.Contain("path=/"));
        }
    }

    [Test]
    public async Task SigningInSetsTheAccessCookieWithTheSameGuardsAsTheRefreshCookie()
    {
        using var response = await this.SignIn(AuthTestHarness.Password);

        var cookie = AccessCookieOf(response);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ValueOf(cookie), Is.Not.Empty);
            Assert.That(cookie, Does.StartWith("__Host-"));
            Assert.That(cookie, Does.Contain("httponly").IgnoreCase);
            Assert.That(cookie, Does.Contain("secure").IgnoreCase);
            Assert.That(cookie, Does.Contain("samesite=strict").IgnoreCase);
            Assert.That(cookie, Does.Contain("path=/"));
            Assert.That(MaxAgeOf(cookie), Is.InRange(1, 15 * 60), "the cookie lapses with the token");
            Assert.That(cookie, Does.Not.Contain("expires=").IgnoreCase, "a browser clock that runs ahead would drop the cookie on arrival");
            Assert.That(cookie, Does.Not.Contain("domain=").IgnoreCase, "the host prefix forbids a domain");
        }
    }

    [Test]
    public async Task RenewingSetsTheAccessCookieAgain()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);

        using var refresh = await this.Refresh(ValueOf(RefreshCookieOf(signIn)));

        Assert.That(ValueOf(AccessCookieOf(refresh)), Is.Not.Empty);
    }

    [Test]
    public async Task TheApiAuthenticatesARequestThatCarriesOnlyTheAccessCookie()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);
        var token = ValueOf(AccessCookieOf(signIn));

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/auth/me", UriKind.Relative));
        request.Headers.Add("Cookie", $"{AuthCookies.AccessName}={token}");

        using var response = await this.client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<UserInfo>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body?.Email, Is.EqualTo(AuthTestHarness.Email));
        }
    }

    [Test]
    public async Task AGarbledAccessCookieIsUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/auth/me", UriKind.Relative));
        request.Headers.Add("Cookie", $"{AuthCookies.AccessName}=not-a-token");

        using var response = await this.client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AnAccessCookieNamedInAnotherCaseIsUnauthorized()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);

        using var response = await this.GetUserInfo($"{AuthCookies.AccessName.ToUpperInvariant()}={ValueOf(AccessCookieOf(signIn))}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "a browser does not hold __HOST- to the prefix, so a sibling subdomain can plant it");
    }

    [Test]
    public async Task TwoAccessCookiesUnderTheExactNameAreUnauthorized()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);
        var token = ValueOf(AccessCookieOf(signIn));

        using var response = await this.GetUserInfo($"{AuthCookies.AccessName}={token}; {AuthCookies.AccessName}={token}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "a host-only cookie exists once, so the second one was planted");
    }

    [TestCase("Bearer not-a-token")]
    [TestCase("Bearer")]
    public async Task AnAuthorizationHeaderWinsOverTheAccessCookie(string authorization)
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(AuthRoute.Path + "/me", UriKind.Relative));
        request.Headers.Add("Cookie", $"{AuthCookies.AccessName}={ValueOf(AccessCookieOf(signIn))}");
        request.Headers.TryAddWithoutValidation("Authorization", authorization);

        using var response = await this.client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "a caller that sends a header chose it over the cookie");
    }

    [Test]
    public async Task ARefreshCookieNamedInAnotherCaseIsRefused()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(AuthRoute.RefreshPath, UriKind.Relative));
        request.Headers.Add("Cookie", $"{AuthCookies.RefreshName.ToUpperInvariant()}={ValueOf(RefreshCookieOf(signIn))}");

        using var response = await this.client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "a planted refresh cookie would sign the browser in as someone else");
    }

    [Test]
    public async Task TheCookieCarriesTheHostPrefix()
    {
        using var response = await this.SignIn(AuthTestHarness.Password);

        Assert.That(RefreshCookieOf(response), Does.StartWith("__Host-"), "the prefix is what a browser enforces the other attributes against");
    }

    [Test]
    public async Task WrongCredentialsAreUnauthorizedAndSetNoCookie()
    {
        using var response = await this.SignIn("not-the-password");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(response.Headers.Contains("Set-Cookie"), Is.False);
        }
    }

    [Test]
    public async Task RenewingSwapsTheCookieForAnother()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);
        var first = ValueOf(RefreshCookieOf(signIn));

        using var refresh = await this.Refresh(first);
        var second = ValueOf(RefreshCookieOf(refresh));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(refresh.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(second, Is.Not.Empty);
        }
    }

    [Test]
    public async Task RenewingWithoutACookieIsRefused()
    {
        using var response = await this.Post(AuthRoute.RefreshPath, cookie: null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task SigningOutClearsTheCookie()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);
        var issued = ValueOf(RefreshCookieOf(signIn));

        using var signOut = await this.Post(AuthRoute.LogoutPath, issued);

        var cleared = RefreshCookieOf(signOut);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signOut.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(ValueOf(cleared), Is.Empty, "a cookie the server no longer honours is sent on every navigation until it is cleared");
            Assert.That(cleared, Does.Contain("expires=Thu, 01 Jan 1970").IgnoreCase, "a cookie the server no longer honours is sent on every navigation until it is cleared");
            Assert.That(ValueOf(AccessCookieOf(signOut)), Is.Empty, "the access cookie would keep the browser signed in");
            Assert.That(AccessCookieOf(signOut), Does.Contain("expires=Thu, 01 Jan 1970").IgnoreCase);
        }
    }

    [Test]
    public async Task SigningOutEverywhereWithOnlyTheAccessCookieClearsBothCookies()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(AuthRoute.Path + "/logout-everywhere", UriKind.Relative));
        request.Headers.Add("Cookie", $"{AuthCookies.AccessName}={ValueOf(AccessCookieOf(signIn))}");

        using var signOut = await this.client.SendAsync(request);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signOut.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(ValueOf(RefreshCookieOf(signOut)), Is.Empty, "the refresh cookie would renew a revoked session");
            Assert.That(ValueOf(AccessCookieOf(signOut)), Is.Empty, "the access cookie would keep the browser signed in");
        }
    }

    [Test]
    public async Task ARefreshTokenAnotherTabJustSpentIsSupersededAndLeavesTheReplacementCookieAlone()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);
        var first = ValueOf(RefreshCookieOf(signIn));

        using var renewed = await this.Refresh(first);
        Assert.That(renewed.StatusCode, Is.EqualTo(HttpStatusCode.OK), "the tab that renewed first must be the one holding the live token");

        using var replayed = await this.Refresh(first);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(replayed.StatusCode, Is.EqualTo(HttpStatusCode.Conflict), "a raced tab retries with the replacement instead of signing out");
            Assert.That(replayed.Headers.Contains("Set-Cookie"), Is.False, "a delete matches by name alone, so it would take the replacement the cookie already holds");
        }
    }

    [Test]
    public async Task AnUnknownRefreshTokenIsRefusedAndTheCookieGoesWithIt()
    {
        using var response = await this.Refresh("this-was-never-issued");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(ValueOf(RefreshCookieOf(response)), Is.Empty, "a token that was never issued is no race, so the cookie goes with it");
            Assert.That(ValueOf(AccessCookieOf(response)), Is.Empty, "a rejected refresh ends the whole session");
        }
    }

    [Test]
    public async Task SigningInMarksTheBrowserAsAKnownDevice()
    {
        using var response = await this.SignIn(AuthTestHarness.Password);

        var cookie = CookieOf(response, DeviceCookie);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ValueOf(cookie), Is.Not.Empty);
            Assert.That(cookie, Does.Contain("httponly").IgnoreCase);
            Assert.That(cookie, Does.Contain("secure").IgnoreCase);
            Assert.That(cookie, Does.Contain("samesite=strict").IgnoreCase);
            Assert.That(cookie, Does.Contain("path=/"));
            Assert.That(cookie, Does.Not.Contain("domain=").IgnoreCase, "the host prefix forbids a domain");
            Assert.That(MaxAgeOf(cookie), Is.InRange((364 * 24 * 60 * 60) + 1, 365 * 24 * 60 * 60), "a device stays known for a year");
        }
    }

    [Test]
    public async Task SigningInAgainReplacesTheDeviceTheBrowserPresents()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(AuthRoute.LoginPath, UriKind.Relative));
        request.Headers.Add("Cookie", $"{DeviceCookie}=presented");
        request.Content = JsonContent.Create(new LoginRequest { Email = AuthTestHarness.Email, Password = AuthTestHarness.Password });

        using var response = await this.client.SendAsync(request);

        Assert.That(this.devices.Replaced, Is.EqualTo(Convert.ToHexString(SHA256.HashData("presented"u8))));
    }

    [Test]
    public async Task SigningOutKeepsTheDeviceKnown()
    {
        using var signIn = await this.SignIn(AuthTestHarness.Password);

        using var signOut = await this.Post(AuthRoute.LogoutPath, ValueOf(RefreshCookieOf(signIn)));

        Assert.That(signOut.Headers.GetValues("Set-Cookie"), Has.None.StartsWith(DeviceCookie));
    }

    [Test]
    public async Task SigningInEndsOnlyTheSessionTheBrowserPresents()
    {
        using var previous = await this.SignIn(AuthTestHarness.Password);
        using var elsewhere = await this.SignIn(AuthTestHarness.Password);

        using var response = await this.SignIn(AuthTestHarness.Password, ValueOf(RefreshCookieOf(previous)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.IsRevoked(previous), Is.True, "its cookie is gone from the browser, so nothing could ever end it");
            Assert.That(this.IsRevoked(elsewhere), Is.False, "another device stays signed in");
            Assert.That(this.IsRevoked(response), Is.False);
        }
    }

    [Test]
    public async Task SigningInWithARefreshCookieNobodyIssuedStillSignsIn()
    {
        using var response = await this.SignIn(AuthTestHarness.Password, "this-was-never-issued");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task AFailedSignInLeavesThePresentedSessionAlone()
    {
        using var previous = await this.SignIn(AuthTestHarness.Password);

        using var response = await this.SignIn("not-the-password", ValueOf(RefreshCookieOf(previous)));

        Assert.That(this.IsRevoked(previous), Is.False, "a mistyped password must not sign the browser out");
    }

    private bool IsRevoked(HttpResponseMessage signIn)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Uri.UnescapeDataString(ValueOf(RefreshCookieOf(signIn))))));

        return this.tokens.All.Single(token => string.Equals(token.TokenHash, hash, StringComparison.Ordinal)).RevokedAt is not null;
    }

    private async Task<HttpResponseMessage> SignIn(string password, string refreshCookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(AuthRoute.LoginPath, UriKind.Relative));
        request.Headers.Add("Cookie", $"{AuthCookies.RefreshName}={refreshCookie}");
        request.Content = JsonContent.Create(new LoginRequest { Email = AuthTestHarness.Email, Password = password });

        return await this.client.SendAsync(request);
    }

    private static string RefreshCookieOf(HttpResponseMessage response)
    {
        return CookieOf(response, AuthCookies.RefreshName);
    }

    private static string AccessCookieOf(HttpResponseMessage response)
    {
        return CookieOf(response, AuthCookies.AccessName);
    }

    private static string CookieOf(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.Single(value => value.StartsWith(name + "=", StringComparison.Ordinal))
            : throw new AssertionException("The response carries no Set-Cookie header");
    }

    private static int MaxAgeOf(string setCookie)
    {
        const string attribute = "max-age=";

        var start = setCookie.IndexOf(attribute, StringComparison.OrdinalIgnoreCase);

        if (start < 0)
            throw new AssertionException("The cookie carries no Max-Age");

        var digits = setCookie[(start + attribute.Length)..].TakeWhile(char.IsAsciiDigit).ToArray();

        return int.Parse(digits, CultureInfo.InvariantCulture);
    }

    private static string ValueOf(string setCookie)
    {
        return setCookie[(setCookie.IndexOf('=', StringComparison.Ordinal) + 1)..setCookie.IndexOf(';', StringComparison.Ordinal)];
    }

    private async Task<HttpResponseMessage> SignIn(string password)
    {
        return await this.client.PostAsJsonAsync(
            new Uri(AuthRoute.LoginPath, UriKind.Relative),
            new LoginRequest { Email = AuthTestHarness.Email, Password = password });
    }

    private async Task<HttpResponseMessage> GetUserInfo(string cookieHeader)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(AuthRoute.Path + "/me", UriKind.Relative));
        request.Headers.Add("Cookie", cookieHeader);

        return await this.client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> Refresh(string cookie)
    {
        return await this.Post(AuthRoute.RefreshPath, cookie);
    }

    private async Task<HttpResponseMessage> Post(string path, string? cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative));

        if (cookie is not null)
            request.Headers.Add("Cookie", $"{AuthCookies.RefreshName}={cookie}");

        return await this.client.SendAsync(request);
    }
}
