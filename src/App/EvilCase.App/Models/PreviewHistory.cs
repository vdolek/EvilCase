namespace EvilBrains.EvilCase.App.Models;

/// <summary>
/// The versions Verze, Porovnat and Upravit of a preview work with, newest first; null while they are not read.
/// </summary>
internal sealed record PreviewHistory(bool OfTranscript, IReadOnlyList<PreviewVersion>? Versions, int Count, int Current, int? Older)
{
    /// <summary>
    /// The history of what has none, a file inside another.
    /// </summary>
    public static readonly PreviewHistory None = new(OfTranscript: false, Versions: null, Count: 0, Current: 0, Older: null);

    public PreviewVersion? Find(int number)
    {
        return this.Versions?.FirstOrDefault(version => version.Number == number);
    }
}
