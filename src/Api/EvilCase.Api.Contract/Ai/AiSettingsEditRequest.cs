using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilCase.Api.Contract.Ai;

public sealed record AiSettingsEditRequest
{
    /// <summary>
    /// Takes a stored key and a cap above zero.
    /// </summary>
    public required bool IsEnabled { get; init; }

    /// <summary>
    /// USD, rounded to cents.
    /// </summary>
    [Range(0, AiLimits.MaxMonthlyCap)]
    public required decimal MonthlyCap { get; init; }

    [Range(typeof(DateTime), AiLimits.EarliestPeriod, AiLimits.LatestPeriod, ParseLimitsInInvariantCulture = true)]
    public required DateTime PeriodStart { get; init; }

    [Required]
    [StringLength(AiLimits.MaxModelLength)]
    public required string FastModel { get; init; }

    [Required]
    [StringLength(AiLimits.MaxModelLength)]
    public required string StrongModel { get; init; }
}
