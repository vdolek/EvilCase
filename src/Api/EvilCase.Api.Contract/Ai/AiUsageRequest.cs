using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilCase.Api.Contract.Ai;

public sealed record AiUsageRequest
{
    /// <summary>
    /// Any moment of the spend period asked for; the current period without it.
    /// </summary>
    [Range(typeof(DateTime), AiLimits.EarliestPeriod, AiLimits.LatestPeriod, ParseLimitsInInvariantCulture = true)]
    public DateTime? Period { get; init; }
}
