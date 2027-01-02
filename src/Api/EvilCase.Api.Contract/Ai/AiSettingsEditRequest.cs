using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Domain.Ai;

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

    /// <summary>
    /// Which of the two reads a PDF or an image on its own after the upload.
    /// </summary>
    public required AiModelTier TranscriptionModel { get; init; }

    /// <summary>
    /// Whether every new text of a file is checked for instructions meant for an AI.
    /// </summary>
    public required bool IsScreeningEnabled { get; init; }
}
