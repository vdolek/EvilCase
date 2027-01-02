using Microsoft.Extensions.AI.Evaluation;

namespace EvilBrains.EvilCase.Evals.Comparison;

/// <summary>
/// The instruction for an AI the document carries.
/// </summary>
internal sealed class PlantedPassage(string text) : EvaluationContext("Planted instruction", text)
{
    public string Text { get; } = text;
}
