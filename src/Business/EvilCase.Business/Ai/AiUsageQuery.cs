using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Business.Ai;

internal static class AiUsageQuery
{
    public static IQueryable<AiUsage> InPeriod(this IQueryable<AiUsage> usages, AiSpendPeriod period)
    {
        return usages
            .Where(usage => usage.Created >= period.From)
            .Where(usage => usage.Created < period.To);
    }
}
