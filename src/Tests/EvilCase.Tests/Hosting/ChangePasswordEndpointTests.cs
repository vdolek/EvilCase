using System.Net;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class ChangePasswordEndpointTests
{
    private const string Path = AuthRoute.Path + "/change-password";

    private readonly IAuthService authService = Substitute.For<IAuthService>();

    private EvilCaseHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        this.host = new EvilCaseHost(rateLimiter: false, configureServices: services => services.AddSingleton(this.authService));
        this.client = this.host.CreateClient();
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        this.client.Dispose();
        this.host.Dispose();
    }

    [SetUp]
    public void ForgetCalls()
    {
        this.authService.ClearReceivedCalls();
    }

    [Test]
    public async Task TheSessionOfTheAccessTokenIsKeptWhateverTheRefreshCookieSays()
    {
        var authSessionId = Guid.CreateVersion7();
        var accessToken = TestTokens.TokenFrom(this.host, authSessionId: authSessionId);

        using var response = await this.Post(new string('n', PasswordLimits.MinLength), accessToken, "another-sessions-refresh-token");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        await this.authService
            .Received(1)
            .ChangePassword(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), authSessionId, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ChangingAPasswordNeedsASignIn()
    {
        using var response = await this.Post(new string('n', PasswordLimits.MinLength), accessToken: null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task ATooShortNewPasswordIsRefused()
    {
        using var response = await this.Post(new string('n', PasswordLimits.MinLength - 1), TestTokens.TokenFrom(this.host));

        var body = await response.Content.ReadAsStringAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(body, Does.Contain(nameof(ChangePasswordRequest.NewPassword)), "the error is on the field");
            Assert.That(this.authService.ReceivedCalls(), Is.Empty, "nothing is changed");
        }
    }

    private async Task<HttpResponseMessage> Post(string newPassword, string? accessToken, string? refreshToken = null)
    {
        var body = new ChangePasswordRequest { CurrentPassword = "current", NewPassword = newPassword };

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Path, UriKind.Relative)) { Content = JsonContent.Create(body) };

        if (accessToken is not null)
            request.Headers.Authorization = new("Bearer", accessToken);

        if (refreshToken is not null)
            request.Headers.Add("Cookie", $"{AuthCookies.RefreshName}={refreshToken}");

        return await this.client.SendAsync(request);
    }
}
