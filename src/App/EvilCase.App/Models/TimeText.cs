using System.Text.RegularExpressions;

namespace EvilBrains.EvilCase.App.Models;

/// <summary>
/// A time of day on the 24-hour clock as the user types it and as a field shows it, <c>9:05</c>.
/// </summary>
public static partial class TimeText
{
    public static string Format(TimeOnly time)
    {
        return time.ToString("H:mm", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Hours alone, hours and minutes separated by a colon, a dot, a comma or a space, or three or four digits
    /// such as <c>930</c>.
    /// </summary>
    public static bool TryParse(string? text, out TimeOnly time)
    {
        time = default;

        var match = TimePattern.Match(text ?? "");
        if (!match.Success)
            return false;

        var hour = int.Parse(match.Groups["hour"].Value, CultureInfo.InvariantCulture);
        var minute = match.Groups["minute"].Success ? int.Parse(match.Groups["minute"].Value, CultureInfo.InvariantCulture) : 0;
        if (hour > 23 || minute > 59)
            return false;

        time = new TimeOnly(hour, minute);

        return true;
    }

    [GeneratedRegex(@"^\s*(?:(?<hour>[0-9]{1,2})(?:\s*[:.,]\s*|\s+)(?<minute>[0-9]{2})|(?<hour>[0-9]{1,2})(?<minute>[0-9]{2})|(?<hour>[0-9]{1,2}))\s*$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TimePattern { get; }
}
