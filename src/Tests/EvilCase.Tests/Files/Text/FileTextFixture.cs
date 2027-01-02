using System.Text;
using System.Threading.Channels;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Files;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilCase.Tests.Files.Text;

/// <summary>
/// The upload, the queue and the worker over the real database, the way the host wires them.
/// </summary>
public abstract class FileTextFixture : TenantFixture
{
    private protected static readonly DateOnly Day = new(2026, 8, 21);

    private ServiceProvider services = null!;

    protected sealed override bool AsHost => true;

    private protected MemoryBlobStore Blobs { get; private set; } = null!;

    private protected TestTimeProvider Time { get; private set; } = null!;

    private protected FileTextWorker Worker { get; private set; } = null!;

    private protected FileWriter Writer { get; private set; } = null!;

    private protected FileTextWriter Texts { get; private set; } = null!;

    private protected FileTextReader Reader { get; private set; } = null!;

    private protected Act Act { get; private set; } = null!;

    [SetUp]
    public async Task SetUpTexts()
    {
        this.Blobs = new MemoryBlobStore();
        this.Time = new TestTimeProvider(new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc));

        this.services = new ServiceCollection()
            .AddScoped<IUserContext>(static _ => new StubUserContext())
            .AddScoped(static provider => TestDatabase.CreateMigratedAsHost(provider.GetRequiredService<IUserContext>()))
            .AddScoped<IDbSession>(static provider => new TransactionalDbSession(provider.GetRequiredService<ApplicationDbContext>()))
            .AddScoped<IFileTextQueue, FileTextQueue>()
            .AddScoped<IFileTextProcessor, FileTextProcessor>()
            .AddSingleton<IFileTextSignal, FileTextSignal>()
            .AddSingleton<IFileBlobStore>(this.Blobs)
            .AddSingleton<TimeProvider>(this.Time)
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .BuildServiceProvider();

        this.Worker = new FileTextWorker(this.services.GetRequiredService<IFileTextSignal>(), this.services.GetRequiredService<IServiceScopeFactory>(), NullLogger<FileTextWorker>.Instance);

        var queue = new FileTextQueue(this.Tenant.Session, this.services.GetRequiredService<IFileTextSignal>(), this.Tenant.UserContext, this.Time);

        this.Writer = new FileWriter(
            this.Tenant.Session, this.Blobs, this.Tenant.UserContext, Channel.CreateUnbounded<FileSignatureCheck>(), queue, NullLogger<FileWriter>.Instance);
        this.Texts = new FileTextWriter(this.Tenant.Session, queue, this.Blobs, this.Tenant.UserContext, this.Time);
        this.Reader = new FileTextReader(this.Tenant.Session);
        this.Act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
    }

    [TearDown]
    public async Task TearDownTexts()
    {
        this.Worker.Dispose();
        await this.services.DisposeAsync();
    }

    private protected async Task<FileListItem> Upload(string fileName, byte[] content, bool withoutModel = false)
    {
        await using var stream = new MemoryStream(content, writable: false);

        var result = await this.Writer.UploadActFile(this.Act.Id, new FileUpload { FileName = fileName, MediaType = null, Content = stream, WithoutModel = withoutModel }, CancellationToken.None);

        return UnionAssert.Holds<UploadedFile>(result).File;
    }

    private protected async Task<FileListItem> Upload(string fileName, string content)
    {
        return await this.Upload(fileName, Encoding.UTF8.GetBytes(content));
    }

    /// <summary>
    /// Works the queue off, rows other tests left there included.
    /// </summary>
    private protected async Task RunWorker()
    {
        while (await this.Worker.ProcessNext(CancellationToken.None))
        {
            // The next one.
        }
    }

    private protected async Task<FileTextPage> Read(Guid fileId, int? version = null, int? textVersion = null, int page = 1, string part = "")
    {
        return UnionAssert.Holds<FileTextPage>(await this.Reader.ReadFileText(fileId, version, part, textVersion, page, CancellationToken.None));
    }
}
