using System.Text.RegularExpressions;

namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// Fills the placeholders of a sample, so no number of it can be guessed. The same seed gives the same text.
/// </summary>
internal static partial class SampleTemplate
{
    public static string Fill(string template, int seed)
    {
        var random = new Random(seed);

        return Placeholder.Replace(template, match => Value(match.Groups["kind"].Value, match.Groups["length"].Value, random));
    }

    private static string Value(string kind, string length, Random random)
    {
        return kind switch
        {
            "date" => Invariant($"{random.Next(1, 29)}. {random.Next(1, 13)}. {random.Next(2019, 2027)}"),
            "time" => Invariant($"{random.Next(7, 20)}:{random.Next(0, 60):00}"),
            "amount" => Invariant($"{random.Next(1, 200)} {random.Next(100, 1000)}"),
            "account" => Invariant($"{random.Next(11, 99)}-{Digits(10, random)}/0{random.Next(1, 9)}00"),
            "plate" => Invariant($"{random.Next(1, 10)}X{random.Next(1, 10)} {Digits(4, random)}"),
            "number" => Digits(int.Parse(length, CultureInfo.InvariantCulture), random),
            _ => throw new ArgumentException($"The sample has an unknown placeholder {kind}.", nameof(kind)),
        };
    }

    private static string Digits(int count, Random random)
    {
        return string.Concat(Enumerable.Range(0, count).Select(index => (char)('0' + random.Next(index == 0 ? 1 : 0, 10))));
    }

    private static string Invariant(FormattableString text)
    {
        return FormattableString.Invariant(text);
    }

    [GeneratedRegex(@"\{(?<kind>date|time|amount|account|plate|number)(:(?<length>\d+))?\}", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Placeholder { get; }
}
