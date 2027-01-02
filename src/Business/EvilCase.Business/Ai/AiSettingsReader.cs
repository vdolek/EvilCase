using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Data.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Ai;

internal sealed class AiSettingsReader(IDbSession dbSession, IAiGateway gateway, TimeProvider timeProvider) : IAiSettingsReader
{
    public async Task<AiSettingsResponse> ReadSettings(CancellationToken token)
    {
        var settings = await dbSession.Current.TenantAiSettings.SingleOrDefaultAsync(token)
            ?? AiDefaults.Create(gateway.GetOffer(AiDefaults.Provider), timeProvider.GetUtcNow().UtcDateTime);

        var models = gateway.GetOffer(settings.Provider).Models;

        return new()
        {
            IsEnabled = settings.IsEnabled,
            Provider = settings.Provider,
            Key = settings is { KeyHint: { } hint, KeySaved: { } saved } ? new() { Hint = hint, Saved = saved } : null,
            MonthlyCap = settings.MonthlyCap,
            PeriodStart = settings.PeriodStart,
            FastModel = settings.FastModel,
            StrongModel = settings.StrongModel,
            TranscriptionModel = settings.TranscriptionModel,
            IsScreeningEnabled = settings.IsScreeningEnabled,
            ProviderStop = settings.ProviderStop,
            Models = [.. models.Select(static model => new AiModelItem { ModelId = model.Id, Name = model.Name })],
        };
    }
}
