using System.Net;
using System.Net.Http.Headers;
using System.Text;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class AiSettingsAccessTests
{
    private const string Settings = """{ "isEnabled": false, "monthlyCap": 50, "periodStart": "2026-12-15T13:30:00Z", "fastModel": "a", "strongModel": "b", "transcriptionModel": "Strong", "isScreeningEnabled": true }""";

    private const string Key = """{ "apiKey": "synthetic-provider-key" }""";

    private readonly IAiSettingsWriter writer = Substitute.For<IAiSettingsWriter>();

    private EvilCaseHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        var reader = Substitute.For<IAiSettingsReader>();
        reader
            .ReadSettings(Arg.Any<CancellationToken>())
            .Returns(new AiSettingsResponse
            {
                IsEnabled = false,
                Provider = AiProvider.Anthropic,
                MonthlyCap = 0,
                PeriodStart = DateTime.UnixEpoch,
                FastModel = "a",
                StrongModel = "b",
                TranscriptionModel = AiModelTier.Strong,
                IsScreeningEnabled = true,
                Models = [],
            });

        var usageReader = Substitute.For<IAiUsageReader>();
        usageReader
            .ReadUsage(Arg.Any<AiUsageRequest>(), Arg.Any<CancellationToken>())
            .Returns(new AiUsageResponse
            {
                From = DateTime.UnixEpoch,
                To = DateTime.UnixEpoch,
                IsCurrent = true,
                HasEarlier = false,
                MonthlyCap = 0,
                Spent = 0,
                CapState = AiCapState.Reached,
                Items = [],
            });

        var tester = Substitute.For<IAiConnectionTester>();
        tester
            .TestConnection(Arg.Any<CancellationToken>())
            .Returns(new AiConnectionTestResponse { FastModel = new() { IsAvailable = true }, StrongModel = new() { IsAvailable = true } });

        this.host = new EvilCaseHost(configureServices: services =>
        {
            services.AddSingleton(usageReader);
            services.AddSingleton(tester);
            services.AddSingleton(reader);
            services.AddSingleton(this.writer);
        });

        this.client = this.host.CreateClient();
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        this.client.Dispose();
        this.host.Dispose();
    }

    [TestCase("PUT", "/api/ai/settings", Settings)]
    [TestCase("PUT", "/api/ai/key", Key)]
    [TestCase("DELETE", "/api/ai/key", null)]
    public async Task OnlyAnAdministratorChangesTheSettings(string method, string path, string? body)
    {
        using var anonymous = await this.Send(method, path, body, role: null);
        using var user = await this.Send(method, path, body, UserRole.User);
        using var admin = await this.Send(method, path, body, UserRole.Admin);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(anonymous.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(user.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(user.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"), "every error response is Problem Details (SDD-004)");
            Assert.That(admin.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        }
    }

    [TestCase("GET", "/api/ai/settings")]
    [TestCase("GET", "/api/ai/usage")]
    [TestCase("POST", "/api/ai/test")]
    public async Task EveryUserReadsTheSettingsAndTheSpendAndTestsTheConnection(string method, string path)
    {
        using var response = await this.Send(method, path, body: null, UserRole.User);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("0001-01-01T00:00:00Z")]
    [TestCase("9999-12-31T23:59:59Z")]
    public async Task APeriodNoCalendarReachesIsRefused(string period)
    {
        using var response = await this.Send("GET", $"/api/ai/usage?period={period}", body: null, UserRole.User);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase("short")]
    [TestCase("synthetic provider key")]
    [TestCase("synthetic-provider-klíč")]
    public async Task AKeyNoHeaderCouldCarryIsRefusedBeforeTheProviderSeesIt(string apiKey)
    {
        this.writer.ClearReceivedCalls();

        using var response = await this.Send("PUT", "/api/ai/key", $$"""{ "apiKey": "{{apiKey}}" }""", UserRole.Admin);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await response.Content.ReadAsStringAsync(), Does.Not.Contain(apiKey), "an error never quotes the key");
            Assert.That(this.writer.ReceivedCalls(), Is.Empty);
        }
    }

    private async Task<HttpResponseMessage> Send(string method, string path, string? body, UserRole? role)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));

        if (role is { } signedIn)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.TokenFrom(this.host, role: signedIn));

        if (body is not null)
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");

        return await this.client.SendAsync(request);
    }
}
