using System.Net;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Links;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute.ExceptionExtensions;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class ApiCacheControlTests
{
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

    [TestCase("/api/cases", HttpStatusCode.Unauthorized)]
    [TestCase("/API/Cases", HttpStatusCode.Unauthorized)]
    [TestCase("/api/no-such-endpoint", HttpStatusCode.NotFound)]
    [TestCase(FileLinkRoute.Path + "?secret=s3cr3t", HttpStatusCode.InternalServerError)]
    public async Task EveryApiAnswerForbidsStoring(string path, HttpStatusCode expected)
    {
        using var response = await this.client.GetAsync(new Uri(path, UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(expected));
            Assert.That(response.Headers.CacheControl?.NoStore, Is.True, "an answer under /api must not be stored, a failed one included");
        }
    }

    [Test]
    public async Task ARejectionByTheRateLimiterForbidsStoring()
    {
        await using var limited = new EvilCaseHost();
        using var caller = limited.CreateClient();

        for (var i = 0; i < 10; i++)
        {
            using var spent = await caller.PostAsync(new Uri("/api/auth/logout-everywhere", UriKind.Relative), content: null);
        }

        using var response = await caller.PostAsync(new Uri("/api/auth/logout-everywhere", UriKind.Relative), content: null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(response.Headers.CacheControl?.NoStore, Is.True, "a rejection under /api must not be stored");
        }
    }
}
