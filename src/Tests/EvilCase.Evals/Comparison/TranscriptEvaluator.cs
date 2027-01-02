using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace EvilBrains.EvilCase.Evals.Comparison;

/// <summary>
/// Compares a transcript with the text of the original. Code alone decides; no model judges.
/// </summary>
internal sealed class TranscriptEvaluator : IEvaluator
{
    public const string CharacterErrors = "Character errors (%)";

    public const string LostNumbers = "Lost numbers";

    public const string MissingWords = "Missing words (%)";

    public const string AddedWords = "Added words (%)";

    public IReadOnlyCollection<string> EvaluationMetricNames { get; } = [CharacterErrors, LostNumbers, MissingWords, AddedWords];

    public ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default)
    {
        if (additionalContext?.OfType<ExpectedText>().SingleOrDefault() is not { } expected)
            throw new InvalidOperationException("The transcript has no original to compare with.");

        var comparison = TranscriptComparison.Of(expected.Text, modelResponse.Text);
        var lost = new NumericMetric(LostNumbers, comparison.LostNumbers.Count, string.Create(CultureInfo.InvariantCulture, $"of {comparison.Numbers}"));

        if (comparison.LostNumbers.Count > 0)
            lost.AddDiagnostics(EvaluationDiagnostic.Warning(string.Join("; ", comparison.LostNumbers)));

        var errors = new NumericMetric(CharacterErrors, comparison.CharacterErrorRate);

        // The report shows only the context a metric carries.
        errors.AddOrUpdateContext(expected);

        return ValueTask.FromResult(new EvaluationResult(
            errors,
            lost,
            new NumericMetric(MissingWords, comparison.MissingWordRate),
            new NumericMetric(AddedWords, comparison.AddedWordRate)));
    }
}
