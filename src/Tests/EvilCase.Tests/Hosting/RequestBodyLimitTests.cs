using System.Net;
using System.Net.Http.Headers;
using EvilBrains.EvilCase.Api.Contract.Comments;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Business.Files;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Hosting;

/// <summary>
/// On Kestrel: the test server enforces no body size.
/// </summary>
public class RequestBodyLimitTests
{
    private const int Cap = 65_536;

    private EvilCaseHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        this.host = new EvilCaseHost(httpsRedirection: false, configureServices: StubWriters);
        this.host.UseKestrel(0);
        this.client = this.host.CreateClient();
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        this.client.Dispose();
        this.host.Dispose();
    }

    [Test]
    public async Task ABodyOverTheCapIsRejected()
    {
        using var content = new ByteArrayContent(new byte[Cap + 1]);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        using var response = await this.client.PostAsync(new Uri(AuthRoute.LoginPath, UriKind.Relative), content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.RequestEntityTooLarge), "an anonymous caller must not make the host read more than the cap");
    }

    [Test]
    public async Task ACommentOverTheCapIsRejected()
    {
        using var request = this.Post("comments");
        request.Content = JsonContent.Create(new CommentEditRequest { Body = new string('a', 2 * Cap) });

        using var response = await this.client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.RequestEntityTooLarge), "a comment has no cap of its own");
    }

    [Test]
    public async Task AnUploadOverTheCapReachesTheWriter()
    {
        using var content = new MultipartFormDataContent { { new ByteArrayContent(new byte[2 * Cap]), "file", "scan.pdf" } };
        using var request = this.Post("files");
        request.Content = content;

        using var response = await this.client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "the stubbed writer knows no act, so the upload got past the cap");
    }

    private static void StubWriters(IServiceCollection services)
    {
        var files = Substitute.For<IFileWriter>();
        files
            .UploadActFile(Arg.Any<Guid>(), Arg.Any<FileUpload>(), Arg.Any<CancellationToken>())
            .Returns(new UploadFileResult(UploadFileFailure.ActNotFound));
        services.AddSingleton(files);
    }

    private HttpRequestMessage Post(string resource)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"/api/acts/{Guid.CreateVersion7()}/{resource}", UriKind.Relative));
        request.Headers.Authorization = TestTokens.BearerFrom(this.host);

        return request;
    }

    [Test]
    public void OnlyUploadsAndTextsRaiseTheCap()
    {
        var raised = this.host.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(static endpoint => endpoint.Metadata.GetMetadata<IRequestSizeLimitMetadata>() is not null)
            .SelectMany(static endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods
                .Select(method => $"{method} /{endpoint.RoutePattern.RawText!.Trim('/')}"))
            .ToList();

        List<string> expected =
        [
            "POST /api/acts/{actId:guid}/files",
            "POST /api/files/{fileId:guid}/versions",
            "PUT /api/file-links",
            "PUT /api/file-links/text",
            "PUT /api/files/{fileId:guid}/text",
            "POST /mcp",
        ];

        Assert.That(raised, Is.EquivalentTo(expected), "a raised cap is a decision about one endpoint");
    }
}
