using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Ai;

internal sealed class AiUsageReader(IDbSession dbSession, IAiGateway gateway, TimeProvider timeProvider) : IAiUsageReader
{
    public async Task<AiUsageResponse> ReadUsage(AiUsageRequest request, CancellationToken token)
    {
        var context = dbSession.Current;
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var settings = await context.TenantAiSettings.SingleOrDefaultAsync(token)
            ?? AiDefaults.Create(gateway.GetOffer(AiDefaults.Provider), now);

        var period = AiSpendPeriod.Containing(settings.PeriodStart, request.Period?.ToUniversalTime() ?? now);

        var groups = await context.AiUsages
            .InPeriod(period)
            .GroupBy(static usage => new { usage.Purpose, usage.Provider, usage.Model })
            .Select(static usages => new
            {
                usages.Key.Purpose,
                usages.Key.Provider,
                usages.Key.Model,
                Calls = usages.Count(),
                InputTokens = usages.Sum(static usage => usage.InputTokens + usage.CacheReadTokens + usage.CacheWriteTokens),
                OutputTokens = usages.Sum(static usage => usage.OutputTokens),
                Cost = usages.Sum(static usage => usage.Cost),
            })
            .OrderBy(static group => group.Purpose)
            .ThenBy(static group => group.Model)
            .ToListAsync(token);

        var items = groups.ConvertAll(group => new AiUsageItem
        {
            Purpose = group.Purpose,
            Model = gateway.GetOffer(group.Provider).FindModel(group.Model)?.Name ?? group.Model,
            Calls = group.Calls,
            InputTokens = group.InputTokens,
            OutputTokens = group.OutputTokens,
            Cost = group.Cost,
        });

        var spent = items.Sum(static item => item.Cost);

        return new()
        {
            From = period.From,
            To = period.To,
            IsCurrent = period.From <= now && now < period.To,
            HasEarlier = await context.AiUsages.AnyAsync(usage => usage.Created < period.From, token),
            MonthlyCap = settings.MonthlyCap,
            Spent = spent,
            CapState = AiCap.State(spent, settings.MonthlyCap),
            Items = items,
        };
    }
}
