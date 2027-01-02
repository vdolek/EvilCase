using System.Diagnostics;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Business.Secrets;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Ai;

internal sealed class AiSettingsWriter(
    IDbSession dbSession, IAiGateway gateway, ISecretCipher cipher, IFileTextQueue texts, IUserContext userContext, TimeProvider timeProvider) : IAiSettingsWriter
{
    private const int HintLength = 4;

    public async Task<AiSettingsUpdateOutcome> UpdateSettings(AiSettingsEditRequest request, CancellationToken token)
    {
        var context = dbSession.Current;
        var cap = decimal.Round(request.MonthlyCap, 2, MidpointRounding.AwayFromZero);

        await using var transaction = await dbSession.BeginTransaction(token);
        await dbSession.LockTenant(userContext, token);

        var settings = await this.ReadOrCreateSettings(token);
        var offer = gateway.GetOffer(settings.Provider);

        if (offer.FindModel(request.FastModel) is null)
            return AiSettingsUpdateOutcome.UnknownFastModel;

        if (offer.FindModel(request.StrongModel) is null)
            return AiSettingsUpdateOutcome.UnknownStrongModel;

        if (request.IsEnabled && settings.KeyHint is null)
            return AiSettingsUpdateOutcome.KeyMissing;

        if (request.IsEnabled && cap == 0)
            return AiSettingsUpdateOutcome.CapMissing;

        await context.TenantAiSettings.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(static row => row.IsEnabled, request.IsEnabled)
                .SetProperty(static row => row.MonthlyCap, cap)
                .SetProperty(static row => row.PeriodStart, request.PeriodStart.ToUniversalTime())
                .SetProperty(static row => row.FastModel, request.FastModel)
                .SetProperty(static row => row.StrongModel, request.StrongModel)
                .SetProperty(static row => row.TranscriptionModel, request.TranscriptionModel)
                .SetProperty(static row => row.IsScreeningEnabled, request.IsScreeningEnabled),
            token);

        await texts.ResumeTranscriptions(token);
        await transaction.CommitAsync(token);

        return AiSettingsUpdateOutcome.Updated;
    }

    public async Task<AiKeySaveOutcome> SaveKey(AiKeyEditRequest request, CancellationToken token)
    {
        var context = dbSession.Current;

        // The key belongs to the provider the tenant has now.
        var provider = await context.TenantAiSettings
            .Select(static row => (AiProvider?)row.Provider)
            .SingleOrDefaultAsync(token);

        try
        {
            await gateway.ListModels(provider ?? AiDefaults.Provider, request.ApiKey, token);
        }
        catch (AiProviderException exception)
        {
            return Of(exception.Failure);
        }

        await using var transaction = await dbSession.BeginTransaction(token);
        await dbSession.LockTenant(userContext, token);

        await this.ReadOrCreateSettings(token);
        await context.TenantAiKeys.ExecuteDeleteAsync(token);

        context.TenantAiKeys.Add(new TenantAiKey { Ciphertext = cipher.Encrypt(request.ApiKey, AiKeyOwner.Of(userContext.TenantId)) });
        await context.SaveChangesAsync(token);

        await context.TenantAiSettings.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(static row => row.KeyHint, request.ApiKey[^HintLength..])
                .SetProperty(static row => row.KeySaved, timeProvider.GetUtcNow().UtcDateTime)
                .SetProperty(static row => row.ProviderStop, (AiProviderStop?)null),
            token);

        await texts.ResumeTranscriptions(token);
        await transaction.CommitAsync(token);

        return AiKeySaveOutcome.Saved;
    }

    public async Task<DeleteOutcome> DeleteKey(CancellationToken token)
    {
        var context = dbSession.Current;

        await using var transaction = await dbSession.BeginTransaction(token);
        await dbSession.LockTenant(userContext, token);

        var rows = await context.TenantAiKeys.ExecuteDeleteAsync(token);

        if (rows == 0)
            return DeleteOutcome.NotFound;

        await context.TenantAiSettings.ExecuteUpdateAsync(
            static setters => setters
                .SetProperty(static row => row.IsEnabled, valueExpression: false)
                .SetProperty(static row => row.KeyHint, (string?)null)
                .SetProperty(static row => row.KeySaved, (DateTime?)null)
                .SetProperty(static row => row.ProviderStop, (AiProviderStop?)null),
            token);

        await transaction.CommitAsync(token);

        return DeleteOutcome.Deleted;
    }

    private static AiKeySaveOutcome Of(AiProviderFailure failure)
    {
        return failure switch
        {
            AiProviderFailure.KeyRejected => AiKeySaveOutcome.Rejected,

            // Nothing but the key varies in the request, so a refused request says nothing about the key.
            AiProviderFailure.Unavailable or AiProviderFailure.RequestRejected or AiProviderFailure.SpendLimitReached or AiProviderFailure.ModelNotFound => AiKeySaveOutcome.ProviderUnavailable,
            _ => throw new UnreachableException(),
        };
    }

    private async Task<TenantAiSettings> ReadOrCreateSettings(CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.TenantAiSettings.SingleOrDefaultAsync(token) is { } stored)
            return stored;

        var created = AiDefaults.Create(gateway.GetOffer(AiDefaults.Provider), timeProvider.GetUtcNow().UtcDateTime);

        context.TenantAiSettings.Add(created);
        await context.SaveChangesAsync(token);

        return created;
    }
}
