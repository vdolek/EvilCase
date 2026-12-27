using System.Diagnostics;
using System.Net;
using System.Text;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Links;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Host;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using OpenTelemetry.Trace;

namespace EvilBrains.EvilCase.Tests.Hosting;

/// <summary>
/// The link store and the file services are fakes; the anonymous endpoint, the tenant it enters and the answers run as in
/// production.
/// </summary>
public class FileLinkEndpointTests
{
    private const string Secret = "s3cr3t";

    private readonly Guid tenantId = Guid.CreateVersion7();

    private readonly Guid userId = Guid.CreateVersion7();

    private readonly Guid targetId = Guid.CreateVersion7();

    private readonly List<(Guid TenantId, Guid UserId, string FileName, string Content)> uploads = [];

    private ConsumedFileLink? link;

    private IFileLinkWriter links = null!;

    private EvilCaseHost host = null!;

    private HttpClient client = null!;

    private SpanCollector spans = null!;

    [OneTimeSetUp]
    public void SetUp()
    {
        this.links = Substitute.For<IFileLinkWriter>();
        this.links
            .ConsumeFileLink(Secret, Arg.Any<CancellationToken>())
            .Returns(_ => this.link is null
                ? new FileLinkConsumeResult(FileLinkConsumeFailure.NotFound)
                : new FileLinkConsumeResult(this.link));

        this.spans = new SpanCollector();

        this.host = new EvilCaseHost(configureServices: services =>
        {
            services.AddSingleton(this.links);
            services.AddLogging(static logging => logging.AddFakeLogging());
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(this.spans));

            // Records the user, tenant and content the upload runs with.
            services.AddScoped(provider =>
            {
                var userContext = provider.GetRequiredService<IUserContext>();
                var writer = Substitute.For<IFileWriter>();

                writer
                    .UploadActFile(this.targetId, Arg.Any<FileUpload>(), Arg.Any<CancellationToken>())
                    .Returns(async call =>
                    {
                        var upload = call.Arg<FileUpload>();
                        using var reader = new StreamReader(upload.Content);

                        this.uploads.Add((userContext.TenantId, userContext.UserId, upload.FileName, await reader.ReadToEndAsync()));

                        return new UploadFileResult(new UploadedFile { Kind = UploadKind.Uploaded, File = File(upload.FileName) });
                    });

                return writer;
            });

            services.AddScoped(provider =>
            {
                var userContext = provider.GetRequiredService<IUserContext>();
                var reader = Substitute.For<IFileReader>();

                reader
                    .OpenFileContent(this.targetId, Arg.Any<int?>(), Arg.Any<CancellationToken>())
                    .Returns(_ => userContext.TenantIdOrDefault == this.tenantId
                        ? new FileDownload { FileName = "zapis.txt", MediaType = "text/plain", Content = new MemoryStream("obsah"u8.ToArray()) }
                        : null);
                reader
                    .OpenFileSignedRevision(this.targetId, 1, 2, Arg.Any<CancellationToken>())
                    .Returns(_ => userContext.TenantIdOrDefault == this.tenantId
                        ? new FileDownload { FileName = "smlouva.pdf", MediaType = "application/pdf", Content = new MemoryStream("podoba"u8.ToArray()) }
                        : null);

                return reader;
            });
        });

        this.client = this.host.CreateClient();
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        this.client.Dispose();
        this.host.Dispose();
        this.spans.Dispose();
    }

    [SetUp]
    public void Forget()
    {
        this.links.ClearReceivedCalls();
        this.uploads.Clear();
        this.link = null;
    }

    [Test]
    public async Task AnUploadRunsAsTheUserAndTenantOfTheLink()
    {
        this.link = this.Link(FileLinkKind.ActUpload);

        using var response = await this.Upload("zapis.txt", "obsah");
        var file = await response.Content.ReadFromJsonAsync<FileListItem>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(file?.FileName, Is.EqualTo("zapis.txt"), "the response returns the stored file");
            Assert.That(this.uploads, Is.EqualTo([(this.tenantId, this.userId, "zapis.txt", "obsah")]), "the anonymous upload runs as the link's user in the link's tenant, named by the link");
        }
    }

    [Test]
    public async Task ALinkRequestIsLoggedWithItsTargetAndUserButNeverItsSecret()
    {
        this.link = this.Link(FileLinkKind.Download) with { Version = 3 };

        var collector = this.host.Services.GetRequiredService<FakeLogCollector>();
        collector.Clear();
        this.spans.Ended.Clear();

        using var response = await this.client.GetAsync(new Uri($"{FileLinkRoute.Path}?{FileLinkRoute.SecretParameter}={Secret}", UriKind.Relative));

        // A span ends after the client has its response.
        Assert.That(() => this.spans.Ended.Where(IsLinkSpan), Is.Not.Empty.After(5000, 20));

        var records = collector.GetSnapshot();
        var request = records.Single(static record => string.Equals(record.Category, typeof(RequestLoggingMiddleware).FullName, StringComparison.Ordinal));
        var scope = request.Scopes
            .OfType<IEnumerable<KeyValuePair<string, object?>>>()
            .SelectMany(static pairs => pairs)
            .GroupBy(static pair => pair.Key, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Last().Value?.ToString(), StringComparer.Ordinal);
        var span = this.spans.Ended.First(IsLinkSpan);

        var written = records
            .SelectMany(static record => record.Scopes.OfType<IEnumerable<KeyValuePair<string, object?>>>().SelectMany(static pairs => pairs))
            .Select(static pair => pair.Value?.ToString())
            .Concat(records.Select(static record => record.Message))
            .Concat(records.SelectMany(static record => record.StructuredState ?? []).Select(static pair => pair.Value))
            .Concat(this.spans.Ended.Select(static ended => ended.DisplayName))
            .Concat(this.spans.Ended.SelectMany(static ended => ended.TagObjects).Select(static tag => tag.Value?.ToString()));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(scope["FileId"], Is.EqualTo(this.targetId.ToString()), "the entry names the target the route does not show");
            Assert.That(scope["Version"], Is.EqualTo("3"));
            Assert.That(scope["UserId"], Is.EqualTo(this.userId.ToString()), "the entry names the user the link acts for");
            Assert.That(span.GetTagItem("evilcase.FileId"), Is.EqualTo(this.targetId.ToString()));
            Assert.That(span.GetTagItem("enduser.id"), Is.EqualTo(this.userId.ToString()));
            Assert.That(written.Where(static text => text?.Contains(Secret, StringComparison.Ordinal) == true), Is.Empty, "the secret of a link reaches no log or span");
        }
    }

    private static bool IsLinkSpan(Activity span)
    {
        return span.GetTagItem("url.path") is FileLinkRoute.Path;
    }

    [Test]
    public async Task AnUnknownOrSpentLinkIsNotFound()
    {
        using var response = await this.Upload("zapis.txt", "obsah");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(this.uploads, Is.Empty, "nothing is stored without a live link");
        }
    }

    [TestCase(FileLinkKind.Download)]
    [TestCase(FileLinkKind.SignedRevisionDownload)]
    public async Task ADownloadLinkDoesNotUpload(FileLinkKind kind)
    {
        this.link = this.Link(kind);

        using var response = await this.Upload("zapis.txt", "obsah");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "a link does only what it was created for");
            Assert.That(this.uploads, Is.Empty);
        }
    }

    [Test]
    public async Task AnInvalidNameIsRefusedBeforeTheLinkIsSpent()
    {
        this.link = this.Link(FileLinkKind.ActUpload);

        using var response = await this.Upload(" ", "obsah");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "the upload checks the name as the multipart upload does");
            await this.links.DidNotReceive().ConsumeFileLink(Arg.Any<string>(), Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task ADownloadSendsTheContentUncachedAndSandboxed()
    {
        this.link = this.Link(FileLinkKind.Download);

        using var response = await this.client.GetAsync(new Uri($"{FileLinkRoute.Path}?{FileLinkRoute.SecretParameter}={Secret}", UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "the download runs in the link's tenant");
            Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo("obsah"));
            Assert.That(response.Headers.CacheControl?.NoStore, Is.True, "a linked download is never cached");
            Assert.That(
                response.Headers.GetValues("Content-Security-Policy").Single(),
                Is.EqualTo("sandbox; frame-ancestors 'none'"),
                "a linked file runs no script on the app's origin");
        }
    }

    [Test]
    public async Task ASignedRevisionLinkServesTheRevisionOfTheVersionAndSignatureItNames()
    {
        this.link = this.Link(FileLinkKind.SignedRevisionDownload) with { Version = 1, Signature = 2 };

        using var response = await this.client.GetAsync(new Uri($"{FileLinkRoute.Path}?{FileLinkRoute.SecretParameter}={Secret}", UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "the download runs in the link's tenant");
            Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo("podoba"), "the link serves the signed revision, not the whole file");
        }
    }

    [Test]
    public async Task AnUploadLinkDoesNotDownload()
    {
        this.link = this.Link(FileLinkKind.ActUpload);

        using var response = await this.client.GetAsync(new Uri($"{FileLinkRoute.Path}?{FileLinkRoute.SecretParameter}={Secret}", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "a link does only what it was created for");
    }

    private static FileListItem File(string fileName)
    {
        return new FileListItem
        {
            FileId = Guid.CreateVersion7(),
            FileName = fileName,
            SizeBytes = 5,
            Created = DateTime.UtcNow,
            Version = 1,
            VersionCount = 1,
        };
    }

    private ConsumedFileLink Link(FileLinkKind kind)
    {
        return new ConsumedFileLink
        {
            TenantId = this.tenantId,
            UserId = this.userId,
            Kind = kind,
            TargetId = this.targetId,
        };
    }

    private async Task<HttpResponseMessage> Upload(string fileName, string content)
    {
        var path = $"{FileLinkRoute.Path}?{FileLinkRoute.SecretParameter}={Secret}&{FileLinkRoute.FileNameParameter}={Uri.EscapeDataString(fileName)}";

        using var body = new StringContent(content, Encoding.UTF8, "text/plain");

        return await this.client.PutAsync(new Uri(path, UriKind.Relative), body);
    }
}
