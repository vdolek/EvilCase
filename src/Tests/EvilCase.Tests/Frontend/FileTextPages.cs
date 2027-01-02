using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Tests.Frontend;

// What the server answers about the text of a file.
internal static class FileTextPages
{
    public static FileTextPage State(FileTextState state, FileTextReason? reason = null, int? pdfPages = null)
    {
        return new FileTextPage
        {
            FileId = Guid.Empty,
            FileName = "Výzva.pdf",
            Version = 1,
            Part = "",
            State = state,
            Reason = reason,
            PdfPageCount = pdfPages,
            Page = 1,
            PageCount = 1,
        };
    }

    public static FileTextPage Text(string text, int textVersion = 1, string? flag = null, bool checkPending = false)
    {
        return State(FileTextState.Done) with
        {
            Text = text,
            TextVersion = new FileTextVersionItem
            {
                Number = textVersion,
                Source = FileTextSource.Model,
                Model = "Claude Opus 5.6",
                Length = text.Length,
                Created = new DateTime(2026, 12, 29, 9, 14, 0, DateTimeKind.Utc),
                AuthorEmail = "jan@example.test",
                FlagReason = flag,
                IsCheckPending = checkPending,
            },
        };
    }
}
