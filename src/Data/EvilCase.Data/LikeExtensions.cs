namespace EvilBrains.EvilCase.Data;

public static class LikeExtensions
{
    /// <summary>
    /// The escape character every <c>LIKE</c> in the application passes to the database.
    /// </summary>
    public const string LikeEscape = "\\";

    /// <summary>
    /// The pattern a search term takes: the term itself, anywhere in the column.
    /// </summary>
    public static string ContainsLikePattern(this string value)
    {
        return $"%{value.Trim().EscapeLikeWildcards()}%";
    }

    /// <summary>
    /// A pattern for a file mark, which compares without spaces: "10 A 1/2025" and "10A 1/2025" are one mark.
    /// </summary>
    public static string WithoutSpaces(this string pattern)
    {
        return pattern.Replace(" ", "", StringComparison.Ordinal);
    }

    public static string EscapeLikeWildcards(this string value)
    {
        return value
            .Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
    }
}
