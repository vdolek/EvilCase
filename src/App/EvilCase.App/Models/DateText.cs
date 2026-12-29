using System.Text.RegularExpressions;

namespace EvilBrains.EvilCase.App.Models;

/// <summary>
/// A day as the user types it and as a field shows it, <c>9. 12. 2026</c>, whatever the browser's language.
/// </summary>
public static partial class DateText
{
    public static string Format(DateOnly date)
    {
        return DateDisplay.Text(date);
    }

    /// <summary>
    /// Day, month and year separated by dots, commas, slashes, dashes or spaces; a two-digit year is one of 2000–2099.
    /// </summary>
    public static bool TryParse(string? text, out DateOnly date)
    {
        date = default;

        var match = DayPattern.Match(text ?? "");
        if (!match.Success)
            return false;

        var day = int.Parse(match.Groups["day"].Value, CultureInfo.InvariantCulture);
        var month = int.Parse(match.Groups["month"].Value, CultureInfo.InvariantCulture);
        var year = int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
        if (match.Groups["year"].Length == 2)
            year += 2000;

        if (year < 1 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
            return false;

        date = new DateOnly(year, month, day);

        return true;
    }

    [GeneratedRegex(@"^\s*(?<day>[0-9]{1,2})(?:\s*[.,/-]\s*|\s+)(?<month>[0-9]{1,2})(?:\s*[.,/-]\s*|\s+)(?<year>[0-9]{4}|[0-9]{2})\s*\.?\s*$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex DayPattern { get; }
}
