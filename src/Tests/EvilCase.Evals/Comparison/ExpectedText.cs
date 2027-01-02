using Microsoft.Extensions.AI.Evaluation;

namespace EvilBrains.EvilCase.Evals.Comparison;

/// <summary>
/// The text of the original for the evaluators.
/// </summary>
internal sealed class ExpectedText(string text) : EvaluationContext("Original", text)
{
    public string Text { get; } = text;
}
