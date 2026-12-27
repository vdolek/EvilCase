using System.Net;
using System.Net.Http.Headers;
using EvilBrains.EvilCase.Api.Contract.ApiTokens;
using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Domain.ApiTokens;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class ResponseCompressionTests
{
    private EvilCaseHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        var apiTokens = Substitute.For<IApiTokenService>();
        apiTokens
            .CreateApiToken(Arg.Any<Guid>(), Arg.Any<ApiTokenCreateRequest>(), Arg.Any<CancellationToken>())
            .Returns(new ApiTokenCreated
            {
                Token = new ApiTokenItem
                {
                    ApiTokenId = Guid.CreateVersion7(),
                    Name = "test",
                    Scope = ApiTokenScope.ReadOnly,
                    Created = DateTime.UnixEpoch,
                    Expires = DateTime.UnixEpoch,
                },
                Secret = "evc_synthetic",
            });

        this.host = new EvilCaseHost(configureServices: services => services.AddSingleton(apiTokens));

        // HTTPS, the scheme the app sees behind the proxy.
        this.client = this.host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        this.client.DefaultRequestHeaders.Authorization = TestTokens.BearerFrom(this.host);
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        this.client.Dispose();
        this.host.Dispose();
    }

    [TestCase("br")]
    [TestCase("gzip")]
    public async Task AJsonApiAnswerIsCompressed(string encoding)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/environment", UriKind.Relative));
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));

        using var response = await this.client.SendAsync(request);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentEncoding, Does.Contain(encoding));
        }
    }

    [TestCase("/api/api-tokens")]
    [TestCase("/API/Api-Tokens/")]
    public async Task TheAnswerCarryingANewApiTokenIsNotCompressed(string path)
    {
        var body = new { name = "test", scope = nameof(ApiTokenScope.ReadOnly), expiresInDays = 30 };

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative)) { Content = JsonContent.Create(body) };
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));

        using var response = await this.client.SendAsync(request);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(response.Content.Headers.ContentEncoding, Is.Empty, "an answer carrying a secret is not compressed (BREACH)");
        }
    }
}
