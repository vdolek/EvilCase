using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// Counts the numbered paragraphs of a Word document in reading order and writes the label Word shows before each.
/// </summary>
internal sealed class DocxNumbering(NumberingDefinitionsPart? part)
{
    /// <summary>
    /// The label of a paragraph that carries a bullet.
    /// </summary>
    public const string Bullet = "\u2022";

    private const int Levels = 9;

    // Word repeats a letter at most this many times.
    private const int MaxLetters = 30;

    private readonly Dictionary<int, NumberingInstance> instances = (part?.Numbering?.Elements<NumberingInstance>() ?? [])
        .Where(static instance => instance.NumberID?.Value is not null)
        .ToDictionary(static instance => instance.NumberID!.Value);

    private readonly Dictionary<int, AbstractNum> definitions = (part?.Numbering?.Elements<AbstractNum>() ?? [])
        .Where(static definition => definition.AbstractNumberId?.Value is not null)
        .ToDictionary(static definition => definition.AbstractNumberId!.Value);

    private readonly Dictionary<string, AbstractNum> linked = (part?.Numbering?.Elements<AbstractNum>() ?? [])
        .Where(static definition => definition.StyleLink?.Val?.Value is not null)
        .DistinctBy(static definition => definition.StyleLink!.Val!.Value!)
        .ToDictionary(static definition => definition.StyleLink!.Val!.Value!, StringComparer.Ordinal);

    private readonly Dictionary<int, DocxNumberingLevel[]> numberings = [];

    private readonly Dictionary<AbstractNum, int?[]> counters = [];

    private readonly HashSet<(int NumberId, int Level)> started = [];

    /// <summary>
    /// Empty where the paragraph shows none.
    /// </summary>
    public string NextLabel(int numberId, int level)
    {
        if (level is < 0 or >= Levels || this.DefinitionOf(numberId) is not { } definition)
            return "";

        if (!this.numberings.TryGetValue(numberId, out var levels))
        {
            levels = LevelsOf(this.instances[numberId], definition);
            this.numberings[numberId] = levels;
        }

        var counted = this.Count(definition, levels, numberId, level);
        var shown = levels[level];

        if (shown.Format == NumberFormatValues.Bullet)
            return Bullet;

        var label = new StringBuilder(shown.Text);

        for (var index = 0; index <= level; index++)
        {
            label.Replace(
                string.Create(CultureInfo.InvariantCulture, $"%{index + 1}"),
                Number(counted[index] ?? levels[index].Start, levels[index].Format, isDecimal: index < level && shown.IsLegal));
        }

        return label.ToString().Trim();
    }

    // A definition made by a list style holds no levels and names the style, whose own definition does.
    private AbstractNum? DefinitionOf(int numberId)
    {
        if (!this.instances.TryGetValue(numberId, out var instance)
            || instance.AbstractNumId?.Val?.Value is not { } definitionId
            || !this.definitions.TryGetValue(definitionId, out var definition))
        {
            return null;
        }

        return definition.NumberingStyleLink?.Val?.Value is { } link && this.linked.TryGetValue(link, out var styled) ? styled : definition;
    }

    private static DocxNumberingLevel[] LevelsOf(NumberingInstance instance, AbstractNum definition)
    {
        var levels = new DocxNumberingLevel[Levels];

        for (var index = 0; index < Levels; index++)
        {
            var own = instance.Elements<LevelOverride>().FirstOrDefault(candidate => candidate.LevelIndex?.Value == index);
            var level = own?.Level ?? definition.Elements<Level>().FirstOrDefault(candidate => candidate.LevelIndex?.Value == index);
            var startOverride = own?.StartOverrideNumberingValue;

            levels[index] = new DocxNumberingLevel
            {
                Text = level?.LevelText?.Val?.Value ?? "",
                Format = level?.NumberingFormat?.Val?.Value,
                Start = startOverride?.Val?.Value ?? level?.StartNumberingValue?.Val?.Value ?? 1,
                IsRestarted = startOverride is not null,
                IsLegal = level?.IsLegalNumberingStyle is not null,
                RestartAfter = level?.LevelRestart?.Val?.Value ?? index,
            };
        }

        return levels;
    }

    // A numbering that overrides the start of a level counts it anew the first time it is used.
    private int?[] Count(AbstractNum definition, DocxNumberingLevel[] levels, int numberId, int level)
    {
        if (!this.counters.TryGetValue(definition, out var counted))
        {
            counted = new int?[Levels];
            this.counters[definition] = counted;
        }

        var restarts = this.started.Add((numberId, level)) && levels[level].IsRestarted;

        counted[level] = counted[level] is { } last && !restarts ? last + 1 : levels[level].Start;

        for (var lower = level + 1; lower < Levels; lower++)
        {
            if (level < levels[lower].RestartAfter)
                counted[lower] = null;
        }

        return counted;
    }

    private static string Number(int number, NumberFormatValues? format, bool isDecimal)
    {
        if (isDecimal || format is not { } shown)
            return number.ToString(CultureInfo.InvariantCulture);

        if (shown == NumberFormatValues.None)
            return "";

        if (shown == NumberFormatValues.LowerLetter)
            return Letter(number, 'a');

        if (shown == NumberFormatValues.UpperLetter)
            return Letter(number, 'A');

        if (shown == NumberFormatValues.LowerRoman)
            return Roman(number).ToLowerInvariant();

        if (shown == NumberFormatValues.UpperRoman)
            return Roman(number);

        return number.ToString(shown == NumberFormatValues.DecimalZero ? "00" : "0", CultureInfo.InvariantCulture);
    }

    // After z Word repeats the letter: aa, bb.
    private static string Letter(int number, char first)
    {
        return number < 1 ? "" : new string((char)(first + ((number - 1) % 26)), Math.Min(((number - 1) / 26) + 1, MaxLetters));
    }

    private static string Roman(int number)
    {
        (int Value, string Numeral)[] numerals =
            [(1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"), (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")];

        var roman = new StringBuilder();

        foreach (var (value, numeral) in numerals)
        {
            for (; number >= value && roman.Length < 32; number -= value)
                roman.Append(numeral);
        }

        return roman.ToString();
    }
}
