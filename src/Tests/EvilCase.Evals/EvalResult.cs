using EvilBrains.EvilCase.Evals.Comparison;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Evals;

internal sealed record EvalResult
{
    public required string Group { get; init; }

    public required string Model { get; init; }

    public required ChatFinishReason? FinishReason { get; init; }

    public required decimal Cost { get; init; }

    /// <summary>
    /// Of a transcription.
    /// </summary>
    public TranscriptComparison? Comparison { get; init; }

    /// <summary>
    /// Of a check for instructions meant for an AI.
    /// </summary>
    public bool? IsRightVerdict { get; init; }
}
