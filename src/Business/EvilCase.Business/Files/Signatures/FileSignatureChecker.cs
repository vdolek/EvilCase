using System.Diagnostics;
using System.Threading.Channels;
using EvilBrains.EvilCase.Business.Tracing;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Files.Signatures;

/// <summary>
/// Verifies the signature of each version an upload stored, one after another, so its first verdict is stored without a
/// preview. A check runs once; one still queued when the process stops is lost.
/// </summary>
internal sealed class FileSignatureChecker(Channel<FileSignatureCheck> checks, IServiceScopeFactory scopeFactory, ILogger<FileSignatureChecker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var check in checks.Reader.ReadAllAsync(stoppingToken))
        {
            using var span = Spans.Source.StartActivity("Verify uploaded signature");
            span?.SetTag("evilcase.FileId", check.FileId);
            span?.SetTag("evilcase.Version", check.Version);

            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();

                var userContext = scope.ServiceProvider.GetRequiredService<IUserContext>();
                var signatures = scope.ServiceProvider.GetRequiredService<IFileSignatureReader>();
                var signers = scope.ServiceProvider.GetRequiredService<IFileSignerReader>();

                using var entered = userContext.Enter(check.TenantId, check.UserId);

                Task verification = check.Kind switch
                {
                    FileSignatureCheckKind.DataMessage => signatures.ReadFileSignature(check.FileId, check.Version, stoppingToken),
                    FileSignatureCheckKind.Signers => signers.VerifyFileSigners(check.FileId, check.Version, stoppingToken),
                    _ => throw new UnreachableException(),
                };

                await verification;
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                span?.AddException(exception);
                span?.SetStatus(ActivityStatusCode.Error, exception.Message);

                // A failed check must not stop the checks after it; the preview verifies the version again.
                logger.LogWarning(exception, "Signature of file {FileAssetId} version {FileVersionNumber} was not verified after its upload", check.FileId, check.Version);
            }
        }
    }
}
