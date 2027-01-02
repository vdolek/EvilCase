using EvilBrains.EvilCase.Evals.Comparison;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Evals;

internal sealed record EvalResult(string Group, string Model, ChatFinishReason? FinishReason, decimal Cost, TranscriptComparison Comparison);
