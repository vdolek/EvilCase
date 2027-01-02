using System.Text;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Evals;

/// <summary>
/// The totals of a run as a Markdown table. It names no sample and quotes no text, so it may leave the computer that
/// measured real pages.
/// </summary>
internal static class EvalSummary
{
    public static string Of(IReadOnlyList<EvalResult> results)
    {
        var summary = new StringBuilder()
            .AppendLine("| Samples | Model | Pages | Cut off or refused | Character errors | Numbers | Missing words | Added words | Cost (USD) |")
            .AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");

        var groups = results
            .GroupBy(static result => (result.Group, result.Model))
            .OrderBy(static group => group.Key.Group, StringComparer.Ordinal)
            .ThenBy(static group => group.Key.Model, StringComparer.Ordinal);

        foreach (var group in groups)
        {
            var comparisons = group.Select(static result => result.Comparison).ToList();
            var numbers = comparisons.Sum(static comparison => comparison.Numbers);
            var words = comparisons.Sum(static comparison => comparison.Words);

            summary.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {group.Key.Group} | {group.Key.Model} | {group.Count()} | {group.Count(static result => result.FinishReason != ChatFinishReason.Stop)} | {Rate(comparisons.Sum(static comparison => comparison.CharacterErrors), comparisons.Sum(static comparison => comparison.Characters)):0.00} % | {numbers - comparisons.Sum(static comparison => comparison.LostNumbers.Count)} of {numbers} | {Rate(comparisons.Sum(static comparison => comparison.MissingWords), words):0.00} % | {Rate(comparisons.Sum(static comparison => comparison.AddedWords), words):0.00} % | {group.Sum(static result => result.Cost):0.0000} |");
        }

        return summary.ToString();
    }

    private static double Rate(int count, int total)
    {
        return total == 0 ? 0 : count * 100d / total;
    }
}
