using System.Threading.Channels;
using EvilBrains.EvilCase.Business.Acts;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Business.Cases;
using EvilBrains.EvilCase.Business.Comments;
using EvilBrains.EvilCase.Business.Contacts;
using EvilBrains.EvilCase.Business.Export;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Links;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Business.Labels;
using EvilBrains.EvilCase.Business.Numbering;
using EvilBrains.EvilCase.Business.Search;
using EvilBrains.EvilCase.Business.Secrets;
using EvilBrains.EvilCase.Business.Seeding;
using EvilBrains.EvilCase.Data;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business;

public static class Bootstrap
{
    public static IServiceCollection AddEvilCaseBusiness(this IServiceCollection services)
    {
        services.AddEvilCaseData();

        // Read at startup: a host without the IANA time-zone data fails here, not on the first use.
        _ = PragueTime.Zone;

        services
            .AddOptions<SecretSettings>()
            .BindConfiguration(SecretSettings.Section, static options => options.ErrorOnUnknownConfiguration = true)
            .Validate(static settings => settings.IsValid, $"{SecretSettings.Section}:{nameof(SecretSettings.EncryptionKey)} must be the Base64 of 32 bytes.")
            .ValidateOnStart();

        services.AddSingleton<ISecretCipher, SecretCipher>();

        services.AddScoped<ICaseReader, CaseReader>();
        services.AddScoped<ICaseWriter, CaseWriter>();
        services.AddScoped<IActReader, ActReader>();
        services.AddScoped<IActWriter, ActWriter>();
        services.AddScoped<ICommentReader, CommentReader>();
        services.AddScoped<ICommentWriter, CommentWriter>();
        services.AddScoped<IContactReader, ContactReader>();
        services.AddScoped<IContactWriter, ContactWriter>();
        services.AddScoped<ILabelReader, LabelReader>();
        services.AddScoped<ILabelWriter, LabelWriter>();
        services.AddScoped<ILabelAssignmentWriter, LabelAssignmentWriter>();
        services.AddScoped<IFileReader, FileReader>();
        services.AddScoped<IFileWriter, FileWriter>();
        services.AddScoped<IFileArchiveReader, FileArchiveReader>();
        services.AddScoped<ITenantExporter, TenantExporter>();
        services.AddScoped<IFileLinkWriter, FileLinkWriter>();
        services.AddHostedService<FileLinkCleanup>();
        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(static _ => SignatureTrust.LoadPostSignum());
        services.AddKeyedSingleton(SignatureTrust.QualifiedKey, static (_, _) => SignatureTrust.LoadQualified());
        services.AddSingleton<ISignatureRevocation, OnlineSignatureRevocation>();
        services.AddScoped<IFileSignatureReader, FileSignatureReader>();
        services.AddScoped<IFileSignerReader, FileSignerReader>();
        services.AddSingleton(static _ => Channel.CreateUnbounded<FileSignatureCheck>(new UnboundedChannelOptions { SingleReader = true }));
        services.AddHostedService<FileSignatureChecker>();
        services.AddFileTexts();
        services.AddScoped<ISearchReader, SearchReader>();
        services.AddScoped<ISampleDataSeeder, SampleDataSeeder>();
        services.AddScoped<ICaseNumberIssuer, CaseNumberIssuer>();
        services.AddScoped<IActNumberIssuer, ActNumberIssuer>();
        services.AddAi();

        return services;
    }

    public static IHealthChecksBuilder AddEvilCaseBusinessHealthChecks(this IHealthChecksBuilder builder, params string[] tags)
    {
        builder.AddEvilCaseDataHealthChecks(tags);

        return builder;
    }

    /// <summary>
    /// Runs after the administrator seed, which is what creates the tenant and the user it hangs on.
    /// </summary>
    public static async Task SeedEvilCaseSampleData(this IHost host, CancellationToken token)
    {
        await using var scope = host.Services.CreateAsyncScope();

        var dbSession = scope.ServiceProvider.GetRequiredService<IDbSession>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<SampleDataSeeder>>();

        // The sample-data seed runs before a tenant is known.
        var user = await dbSession.Current.Users
            .IgnoreQueryFilters()
            .OrderBy(static user => user.Created)
            .ThenBy(static user => user.Id)
            .FirstOrDefaultAsync(token);

        if (user is null)
        {
            logger.LogInformation("Sample data seed skipped, no user exists yet");
            return;
        }

        var seeder = scope.ServiceProvider.GetRequiredService<ISampleDataSeeder>();

        await seeder.SeedSampleData(user.TenantId, user.Id, token);
    }

    private static void AddFileTexts(this IServiceCollection services)
    {
        services
            .AddOptions<FileTextSettings>()
            .BindConfiguration(FileTextSettings.Section, static options => options.ErrorOnUnknownConfiguration = true)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IFileTextReader, FileTextReader>();
        services.AddScoped<IFileTextWriter, FileTextWriter>();
        services.AddScoped<IFileTextQueue, FileTextQueue>();
        services.AddScoped<IFileTextProcessor, FileTextProcessor>();
        services.AddScoped<IFileTextContentReader, FileTextContentReader>();
        services.AddScoped<IFileTranscriber, FileTranscriber>();
        services.AddSingleton<IPageTranscriber, PageTranscriber>();
        services.AddScoped<IFileTextScreener, FileTextScreener>();
        services.AddSingleton<IFileTextSignal, FileTextSignal>();
        services.AddHostedService<FileTextWorker>();
    }

    private static void AddAi(this IServiceCollection services)
    {
        services.AddScoped<IAiSettingsReader, AiSettingsReader>();
        services.AddScoped<IAiSettingsWriter, AiSettingsWriter>();
        services.AddScoped<IAiKeyReader, AiKeyReader>();
        services.AddScoped<IAiLedger, AiLedger>();
        services.AddScoped<IAiService, AiService>();
        services.AddScoped<IAiUsageReader, AiUsageReader>();
        services.AddScoped<IAiConnectionTester, AiConnectionTester>();
    }
}
