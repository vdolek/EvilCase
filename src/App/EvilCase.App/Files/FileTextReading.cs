using System.Text;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.App.Files;

internal static class FileTextReading
{
    private const int MaxPages = FileLimits.MaxTextLength / FileLimits.TextPageLength;

    /// <summary>
    /// The whole text of the wording <paramref name="first"/> is the first page of, or the start of one longer than the limit
    /// for an edit, whatever wording comes meanwhile.
    /// </summary>
    public static async Task<string> ReadWhole(this IFileTextsClient texts, FileTextPage first, CancellationToken token)
    {
        var text = new StringBuilder(first.Text);

        for (var number = 2; number <= Math.Min(first.PageCount, MaxPages); number++)
        {
            var next = await texts.ReadFileText(first.FileId, first.Version, first.Part, first.TextVersion?.Number, number, token);

            text.Append(next.Text);
        }

        return text.ToString();
    }
}
