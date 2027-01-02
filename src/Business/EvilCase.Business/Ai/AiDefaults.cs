using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Time;

namespace EvilBrains.EvilCase.Business.Ai;

/// <summary>
/// What a tenant that never saved its settings has.
/// </summary>
internal static class AiDefaults
{
    public const AiProvider Provider = AiProvider.Anthropic;

    public static TenantAiSettings Create(AiModelOffer offer, DateTime now)
    {
        return new()
        {
            IsEnabled = false,
            Provider = Provider,
            MonthlyCap = 0,
            PeriodStart = PragueTime.MonthStart(now),
            FastModel = offer.DefaultFastModel,
            StrongModel = offer.DefaultStrongModel,
            TranscriptionModel = AiModelTier.Strong,
            IsScreeningEnabled = true,
        };
    }
}
