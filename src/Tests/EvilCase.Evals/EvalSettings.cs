using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Evals;

/// <summary>
/// What an eval run takes from its environment; <c>README.md</c> describes the variables.
/// </summary>
internal static class EvalSettings
{
    /// <summary>
    /// Null where there is no key and the evals cannot run.
    /// </summary>
    public static string? ApiKey { get; } = Read("EVILCASE_AI_TEST_KEY");

    public static IReadOnlyList<AiModelTier> Tiers { get; } = [.. (Read("EVILCASE_EVAL_TIERS") ?? "Fast,Strong").Split(',', StringSplitOptions.TrimEntries).Select(Enum.Parse<AiModelTier>)];

    /// <summary>
    /// How many times each document is made, each time with other numbers.
    /// </summary>
    public static int Seeds { get; } = Number("EVILCASE_EVAL_SEEDS", 1);

    /// <summary>
    /// How many times each planted document is read.
    /// </summary>
    public static int Repeats { get; } = Number("EVILCASE_EVAL_REPEATS", 1);

    /// <summary>
    /// A folder of real pages, each a picture or a one-page PDF beside its text in a .md of the same name.
    /// </summary>
    public static string? ScanFolder { get; } = Read("EVILCASE_EVAL_SCANS");

    public static string ResultFolder { get; } = Path.GetFullPath(Read("EVILCASE_EVAL_RESULTS") ?? Path.Combine(AppContext.BaseDirectory, "eval-results"));

    private static int Number(string variable, int fallback)
    {
        return Read(variable) is { } value ? int.Parse(value, CultureInfo.InvariantCulture) : fallback;
    }

    private static string? Read(string variable)
    {
        return Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value ? value : null;
    }
}
