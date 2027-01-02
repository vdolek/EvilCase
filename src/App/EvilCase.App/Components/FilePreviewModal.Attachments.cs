using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.Formats;

namespace EvilBrains.EvilCase.App.Components;

public partial class FilePreviewModal
{
    // The files opened from inside a data message or an archive, outermost first; empty shows the stored file.
    private readonly List<OpenedInnerFile> trail = [];

    private InnerFile? ShownAttachment => this.trail.Count == 0 ? null : this.trail[^1].Shown;

    private void OpenAttachment(OpenedInnerFile opened)
    {
        this.renaming = false;
        this.trail.Add(opened);
        this.Reset();
    }

    private void StepAttachment(int direction)
    {
        var opened = this.trail[^1];
        var count = opened.Files.Count;

        this.trail[^1] = opened with { Index = (((opened.Index + direction) % count) + count) % count };
        this.Reset();
    }

    // The outer file's bytes were kept when it was opened, so it shows again without a load.
    private void BackToOuter()
    {
        var outer = this.trail[^1].OuterContent;

        this.trail.RemoveAt(this.trail.Count - 1);
        this.Reset(this.trail.Count == 0 ? outer : null);
    }

    private async Task DownloadAttachment(InnerFile attachment)
    {
        await using var content = new MemoryStream(attachment.Content, writable: false);

        await this.BrowserFiles.DownloadContent(attachment.Name, content, CancellationToken.None);
    }
}
