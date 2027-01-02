using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// How the texts of files are made.
/// </summary>
internal sealed class FileTextSettings
{
    public const string Section = "EvilBrains:EvilCase:FileTexts";

    /// <summary>
    /// The runs of one text that may fail before it is given up; for a model, one after another without a page finished.
    /// </summary>
    [Range(1, 20)]
    public int MaxAttempts { get; init; } = 5;

    /// <summary>
    /// The pages a model transcribes at the same time, over all files and tenants.
    /// </summary>
    [Range(1, 32)]
    public int ConcurrentPages { get; init; } = 4;

    /// <summary>
    /// The pages of the longest PDF that is transcribed without being asked for.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int AutomaticPages { get; init; } = 50;

    /// <summary>
    /// The pages of the longest PDF that is transcribed at all.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int MaxPages { get; init; } = 500;
}
