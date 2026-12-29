using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Api.Contract.Ai;

/// <summary>
/// The spend of one period. The periods follow from the period start set now, so changing it redraws the past ones too.
/// </summary>
public sealed record AiUsageResponse
{
    public required DateTime From { get; init; }

    /// <summary>
    /// Exclusive; the next period starts here.
    /// </summary>
    public required DateTime To { get; init; }

    public required bool IsCurrent { get; init; }

    /// <summary>
    /// Something was spent before the period.
    /// </summary>
    public required bool HasEarlier { get; init; }

    /// <summary>
    /// USD, the cap set now.
    /// </summary>
    public required decimal MonthlyCap { get; init; }

    /// <summary>
    /// USD, unrounded.
    /// </summary>
    public required decimal Spent { get; init; }

    public required AiCapState CapState { get; init; }

    public required IReadOnlyList<AiUsageItem> Items { get; init; }
}
