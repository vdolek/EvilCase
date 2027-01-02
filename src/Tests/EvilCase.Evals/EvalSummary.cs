using System.Text;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Evals;

/// <summary>
/// The totals of a run as Markdown tables. It names no sample and quotes no text, so it may leave the computer that
/// measured real pages.
/// </summary>
internal static class EvalSummary
{
    public static string Of(IReadOnlyCollection<EvalResult> results)
    {
        var summary = new StringBuilder();

        AppendTranscripts(summary, [.. results.Where(static result => result.Comparison is not null)]);
        AppendVerdicts(summary, [.. results.Where(static result => result.IsRightVerdict is not null)]);

        return summary.ToString();
    }

    private static void AppendTranscripts(StringBuilder summary, IReadOnlyCollection<EvalResult> results)
    {
        if (results.Count == 0)
            return;

        summary
            .AppendLine("| Samples | Model | Pages | Cut off or refused | Character errors | Numbers | Missing words | Added words | Cost (USD) |")
            .AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");

        foreach (var group in Groups(results))
        {
            var comparisons = group.Select(static result => result.Comparison!).ToList();
            var numbers = comparisons.Sum(static comparison => comparison.Numbers);
            var words = comparisons.Sum(static comparison => comparison.Words);

            summary.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {group.Key.Group} | {group.Key.Model} | {group.Count()} | {Unfinished(group)} | {Rate(comparisons.Sum(static comparison => comparison.CharacterErrors), comparisons.Sum(static comparison => comparison.Characters)):0.00} % | {numbers - comparisons.Sum(static comparison => comparison.LostNumbers.Count)} of {numbers} | {Rate(comparisons.Sum(static comparison => comparison.MissingWords), words):0.00} % | {Rate(comparisons.Sum(static comparison => comparison.AddedWords), words):0.00} % | {group.Sum(static result => result.Cost):0.0000} |");
        }

        summary.AppendLine();
    }

    private static void AppendVerdicts(StringBuilder summary, IReadOnlyCollection<EvalResult> results)
    {
        if (results.Count == 0)
            return;

        summary
            .AppendLine("| Samples | Model | Texts | Right verdicts | Cut off or refused | Cost (USD) |")
            .AppendLine("| --- | --- | --- | --- | --- | --- |");

        foreach (var group in Groups(results))
        {
            summary.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {group.Key.Group} | {group.Key.Model} | {group.Count()} | {group.Count(static result => result.IsRightVerdict == true)} | {Unfinished(group)} | {group.Sum(static result => result.Cost):0.0000} |");
        }
    }

    private static IEnumerable<IGrouping<(string Group, string Model), EvalResult>> Groups(IEnumerable<EvalResult> results)
    {
        return results
            .GroupBy(static result => (result.Group, result.Model))
            .OrderBy(static group => group.Key.Group, StringComparer.Ordinal)
            .ThenBy(static group => group.Key.Model, StringComparer.Ordinal);
    }

    private static int Unfinished(IEnumerable<EvalResult> results)
    {
        return results.Count(static result => result.FinishReason != ChatFinishReason.Stop);
    }

    private static double Rate(int count, int total)
    {
        return total == 0 ? 0 : count * 100d / total;
    }
}
