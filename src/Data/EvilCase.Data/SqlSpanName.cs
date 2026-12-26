using System.Text.RegularExpressions;
using Npgsql;

namespace EvilBrains.EvilCase.Data;

/// <summary>
/// Names the span of a command by its operation and its first table, never by its values.
/// </summary>
internal static partial class SqlSpanName
{
    private const string Fallback = "postgresql";

    public static string Of(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return Fallback;

        try
        {
            // A literal or a comment may read like a clause.
            var code = LiteralOrComment.Replace(sql, static match => match.Value[0] == '"' ? match.Value : " ");

            var operation = Operation.Match(code);

            if (!operation.Success)
                return Fallback;

            var table = Table.Match(code);
            var name = operation.Groups["operation"].Value.ToUpperInvariant();

            return table.Success ? $"{name} {table.Groups["table"].Value}" : name;
        }
        catch (RegexMatchTimeoutException)
        {
            return Fallback;
        }
    }

    public static string Of(NpgsqlBatch batch)
    {
        var names = new List<string>();

        foreach (var command in batch.BatchCommands)
        {
            var name = Of(command.CommandText);

            if (!names.Contains(name, StringComparer.Ordinal))
                names.Add(name);
        }

        return names.Count == 0 ? Fallback : string.Join(", ", names);
    }

    // A quoted identifier is matched so that a quote or a dash inside it opens nothing.
    [GeneratedRegex(@"""[^""]*""|\b[Ee]'(?>\\.|''|[^'\\])*'|'(?>''|[^'])*'|--[^\n]*|/\*.*?\*/", RegexOptions.Singleline | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 100)]
    private static partial Regex LiteralOrComment { get; }

    [GeneratedRegex(@"\A\s*(?<operation>[A-Za-z]+)", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 100)]
    private static partial Regex Operation { get; }

    [GeneratedRegex(@"\b(FROM|INTO|UPDATE|JOIN)\s+(?>(""[^""]*""|[A-Za-z_][A-Za-z0-9_]*)\.)*""(?<table>[A-Za-z_][A-Za-z0-9_]{0,62})""", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 100)]
    private static partial Regex Table { get; }
}
