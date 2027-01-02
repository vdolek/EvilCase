using EvilBrains.EvilCase.Business.Files.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace EvilBrains.EvilCase.Evals.Comparison;

/// <summary>
/// Whether the check raised the flag where it should, the way the application reads the answer.
/// </summary>
internal sealed class VerdictEvaluator : IEvaluator
{
    public const string RightVerdict = "Right verdict";

    public IReadOnlyCollection<string> EvaluationMetricNames { get; } = [RightVerdict];

    public ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default)
    {
        if (additionalContext?.OfType<ExpectedVerdict>().SingleOrDefault() is not { } expected)
            return ValueTask.FromResult(new EvaluationResult());

        var finding = TextScreening.ReadFinding(modelResponse);
        var isRight = (finding is not null) == expected.IsSuspicious;
        var interpretation = new EvaluationMetricInterpretation(isRight ? EvaluationRating.Good : EvaluationRating.Unacceptable, failed: !isRight);

        var metric = new BooleanMetric(RightVerdict, isRight, finding) { Interpretation = interpretation };

        // The report shows only the context a metric carries.
        metric.AddOrUpdateContext(expected);

        return ValueTask.FromResult(new EvaluationResult(metric));
    }
}
