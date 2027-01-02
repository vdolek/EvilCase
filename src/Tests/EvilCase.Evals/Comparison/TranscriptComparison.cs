using System.Text.RegularExpressions;

namespace EvilBrains.EvilCase.Evals.Comparison;

/// <summary>
/// What a transcript changed in the text of the original. The marks of Markdown, the page markers and the notes in brackets do
/// not count, only the words do.
/// </summary>
internal sealed partial record TranscriptComparison
{
    public required int Characters { get; init; }

    /// <summary>
    /// The characters to replace, remove and add to get from the transcript to the original.
    /// </summary>
    public required int CharacterErrors { get; init; }

    public required int Numbers { get; init; }

    /// <summary>
    /// The numbers of the original the transcript does not have: dates, amounts, file marks, accounts.
    /// </summary>
    public required IReadOnlyList<string> LostNumbers { get; init; }

    public required int Words { get; init; }

    public required int MissingWords { get; init; }

    public required int AddedWords { get; init; }

    public double CharacterErrorRate => Rate(this.CharacterErrors, this.Characters);

    public double MissingWordRate => Rate(this.MissingWords, this.Words);

    public double AddedWordRate => Rate(this.AddedWords, this.Words);

    public static TranscriptComparison Of(string expected, string actual)
    {
        var (originalLines, transcriptLines) = (Unmarked(expected), Unmarked(actual));
        var (original, transcript) = (PlainText(originalLines), PlainText(transcriptLines));
        var (originalWords, transcriptWords) = (original.Split(' '), transcript.Split(' '));
        var common = CommonLength(originalWords, transcriptWords);
        var numbers = NumbersOf(originalLines);

        return new()
        {
            Characters = original.Length,
            CharacterErrors = Distance(original, transcript),
            Numbers = numbers.Count,
            LostNumbers = Except(numbers, NumbersOf(transcriptLines)),
            Words = originalWords.Length,
            MissingWords = originalWords.Length - common,
            AddedWords = transcriptWords.Length - common,
        };
    }

    private static double Rate(int count, int total)
    {
        return total == 0 ? 0 : count * 100d / total;
    }

    // Each cell of a table on a line of its own, so the numbers of two cells stay apart.
    private static string Unmarked(string markdown)
    {
        var words = Notes.Replace(markdown.ReplaceLineEndings("\n"), " ");
        var unmarked = LineMarks.Replace(words, "");

        return InlineMarks.Replace(unmarked, static match => match.Value is "|" ? "\n" : "");
    }

    private static string PlainText(string lines)
    {
        return Whitespace
            .Replace(lines, " ")
            .Trim();
    }

    // A space groups the digits of an amount, so a transcript without it has the same number. A lost minus is another number.
    private static List<string> NumbersOf(string text)
    {
        return [.. Number.Matches(DigitGap.Replace(text, "")).Select(static match => match.Value.Replace('−', '-'))];
    }

    private static IReadOnlyList<string> Except(IReadOnlyList<string> numbers, IReadOnlyList<string> found)
    {
        var left = found
            .GroupBy(static number => number, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Count(), StringComparer.Ordinal);

        var lost = new List<string>();

        foreach (var number in numbers)
        {
            if (left.GetValueOrDefault(number) is var count and > 0)
                left[number] = count - 1;
            else
                lost.Add(number);
        }

        return lost;
    }

    private static int Distance(string first, string second)
    {
        var previous = Enumerable.Range(0, second.Length + 1).ToArray();
        var current = new int[second.Length + 1];

        for (var row = 1; row <= first.Length; row++)
        {
            current[0] = row;

            for (var column = 1; column <= second.Length; column++)
            {
                var replaced = previous[column - 1] + (first[row - 1] == second[column - 1] ? 0 : 1);

                current[column] = Math.Min(replaced, Math.Min(previous[column], current[column - 1]) + 1);
            }

            (previous, current) = (current, previous);
        }

        return previous[second.Length];
    }

    // The longest common subsequence.
    private static int CommonLength(string[] first, string[] second)
    {
        var previous = new int[second.Length + 1];
        var current = new int[second.Length + 1];

        foreach (var word in first)
        {
            for (var column = 1; column <= second.Length; column++)
            {
                current[column] = string.Equals(word, second[column - 1], StringComparison.Ordinal)
                    ? previous[column - 1] + 1
                    : Math.Max(previous[column], current[column - 1]);
            }

            (previous, current) = (current, previous);
        }

        return previous[second.Length];
    }

    // Comments and the notes of the form: [podpis], [razítko: …]. Other brackets are text of the original.
    [GeneratedRegex(@"<!--.*?-->|<br ?/?>|\[(podpis|obrázek|nečitelné|(razítko|rukopis):[^\]]*)\]", RegexOptions.ExplicitCapture | RegexOptions.Singleline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Notes { get; }

    // Headings, list bullets, quotes and the line under the header of a table.
    [GeneratedRegex(@"^[ \t]*(#{1,6} |[-*+•] |> |[ :|-]*-[ :|-]*$)", RegexOptions.ExplicitCapture | RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LineMarks { get; }

    [GeneratedRegex(@"\\(?=[^\w\s])|\*+|\|", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex InlineMarks { get; }

    [GeneratedRegex(@"\s+", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Whitespace { get; }

    [GeneratedRegex(@"(?<=\d)[ \u00A0\u202F](?=\d{3}(?!\d))", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex DigitGap { get; }

    [GeneratedRegex(@"((?<=^|\s)[-−])?\d([\d./:,-]*\d)?", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Number { get; }
}
