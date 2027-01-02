using System.Text;
using System.Threading.Channels;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Business.Secrets;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Files;
using EvilBrains.EvilCase.Tests.Ai;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Files.Text;

/// <summary>
/// The upload, the queue and the worker over the real database, the way the host wires them.
/// </summary>
public abstract class FileTextFixture : TenantFixture
{
    private protected static readonly DateOnly Day = new(2026, 8, 21);

    private static readonly SecretCipher Cipher = new(Options.Create(new SecretSettings { EncryptionKey = Convert.ToBase64String(new byte[32]) }));

    private ServiceProvider services = null!;

    protected sealed override bool AsHost => true;

    private protected MemoryBlobStore Blobs { get; private set; } = null!;

    private protected TestTimeProvider Time { get; private set; } = null!;

    private protected FileTextWorker Worker { get; private set; } = null!;

    private protected FileTextQueue Queue { get; private set; } = null!;

    private protected FileWriter Writer { get; private set; } = null!;

    private protected FileTextWriter Texts { get; private set; } = null!;

    private protected FileTextReader Reader { get; private set; } = null!;

    private protected Act Act { get; private set; } = null!;

    private protected IAiGateway Gateway { get; private set; } = null!;

    /// <summary>
    /// The model of both tiers.
    /// </summary>
    private protected PageModel Model { get; private set; } = null!;

    [SetUp]
    public async Task SetUpTexts()
    {
        this.Blobs = new MemoryBlobStore();
        this.Time = new TestTimeProvider(new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc));

        this.Model = new PageModel();
        this.Gateway = Substitute.For<IAiGateway>();
        this.Gateway.GetOffer(Arg.Any<AiProvider>()).Returns(TestAiOffer.Create());
        this.Gateway.CreateChatClient(Arg.Any<AiProvider>(), Arg.Any<string>(), Arg.Any<string>()).Returns(this.Model);
        this.Gateway.ReadTokens(Arg.Any<AiProvider>(), Arg.Any<UsageDetails>()).Returns(new AiTokens { Input = 1, CacheRead = 0, CacheWrite = 0, Output = 1 });

        this.services = new ServiceCollection()
            .AddScoped<IUserContext>(static _ => new StubUserContext())
            .AddScoped(static provider => TestDatabase.CreateMigratedAsHost(provider.GetRequiredService<IUserContext>()))
            .AddScoped<IDbSession>(static provider => new TransactionalDbSession(provider.GetRequiredService<ApplicationDbContext>()))
            .AddScoped<IFileTextQueue, FileTextQueue>()
            .AddScoped<IFileTextProcessor, FileTextProcessor>()
            .AddScoped<IFileTextContentReader, FileTextContentReader>()
            .AddScoped<IFileTranscriber, FileTranscriber>()
            .AddSingleton<IPageTranscriber, PageTranscriber>()
            .AddScoped<IFileTextScreener, FileTextScreener>()
            .AddScoped<IAiService, AiService>()
            .AddScoped<IAiKeyReader, AiKeyReader>()
            .AddScoped<IAiLedger, AiLedger>()
            .AddSingleton(this.Gateway)
            .AddSingleton<ISecretCipher>(Cipher)
            .AddSingleton(TestFileTextSettings.Default)
            .AddSingleton<IFileTextSignal, FileTextSignal>()
            .AddSingleton<IFileBlobStore>(this.Blobs)
            .AddSingleton<TimeProvider>(this.Time)
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .BuildServiceProvider();

        this.Worker = new FileTextWorker(this.services.GetRequiredService<IFileTextSignal>(), this.services.GetRequiredService<IServiceScopeFactory>(), TestFileTextSettings.Default, NullLogger<FileTextWorker>.Instance);
        this.Queue = new FileTextQueue(this.Tenant.Session, this.services.GetRequiredService<IFileTextSignal>(), this.Tenant.UserContext, this.Time);

        this.Writer = new FileWriter(
            this.Tenant.Session, this.Blobs, this.Tenant.UserContext, Channel.CreateUnbounded<FileSignatureCheck>(), this.Queue, NullLogger<FileWriter>.Instance);
        this.Texts = new FileTextWriter(this.Tenant.Session, this.Queue, this.Blobs, this.Gateway, this.Tenant.UserContext, TestFileTextSettings.Default, this.Time);
        this.Reader = new FileTextReader(this.Tenant.Session, this.Blobs, this.Gateway);
        this.Act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
    }

    [TearDown]
    public async Task TearDownTexts()
    {
        this.Worker.Dispose();
        this.Model.Dispose();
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
        while (await this.Worker.ProcessNext(FileTextWork.Conversion, CancellationToken.None)
            || await this.Worker.ProcessNext(FileTextWork.Transcription, CancellationToken.None)
            || await this.Worker.ProcessNext(FileTextWork.Screening, CancellationToken.None))
        {
            // The next one.
        }
    }

    private protected async Task SwitchOnAi(AiModelTier transcriptionModel = AiModelTier.Strong, bool isScreeningEnabled = false)
    {
        const string key = "synthetic-provider-key";

        this.Tenant.Context.TenantAiKeys.Add(new TenantAiKey { Ciphertext = Cipher.Encrypt(key, AiKeyOwner.Of(this.Tenant.UserContext.TenantId)) });
        this.Tenant.Context.TenantAiSettings.Add(new TenantAiSettings
        {
            IsEnabled = true,
            Provider = AiProvider.Anthropic,
            MonthlyCap = 50,
            PeriodStart = this.Time.GetUtcNow().UtcDateTime.AddHours(-1),
            FastModel = TestAiOffer.Fast,
            StrongModel = TestAiOffer.Strong,
            TranscriptionModel = transcriptionModel,
            IsScreeningEnabled = isScreeningEnabled,
            KeyHint = key[^4..],
            KeySaved = this.Time.GetUtcNow().UtcDateTime,
        });

        await this.Tenant.Context.SaveChangesAsync();
    }

    private protected async Task<FileTextPage> Read(Guid fileId, int? version = null, int? textVersion = null, int page = 1, string part = "")
    {
        return UnionAssert.Holds<FileTextPage>(await this.Reader.ReadFileText(fileId, version, part, textVersion, page, CancellationToken.None));
    }
}
