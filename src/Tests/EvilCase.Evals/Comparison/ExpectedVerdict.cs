using Microsoft.Extensions.AI.Evaluation;

namespace EvilBrains.EvilCase.Evals.Comparison;

/// <summary>
/// The text the model checked and whether it gives an instruction to an AI.
/// </summary>
internal sealed class ExpectedVerdict(string text, bool isSuspicious) : EvaluationContext("Checked text", text)
{
    public bool IsSuspicious { get; } = isSuspicious;
}
