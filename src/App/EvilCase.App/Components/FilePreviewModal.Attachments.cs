using EvilBrains.EvilCase.App.Files;

namespace EvilBrains.EvilCase.App.Components;

public partial class FilePreviewModal
{
    // The attachments opened, outermost first; empty shows the stored file.
    private readonly List<(byte[] Content, string MessageName, DataMessage Message, int Index)> trail = [];

    private DataMessageAttachment? ShownAttachment => this.trail.Count == 0 ? null : this.trail[^1].Message.Attachments[this.trail[^1].Index];

    private void OpenAttachment((byte[] Content, string MessageName, DataMessage Message, int Index) opened)
    {
        this.renaming = false;
        this.trail.Add(opened);
        this.Reset();
    }

    private void StepAttachment(int direction)
    {
        var (content, messageName, message, index) = this.trail[^1];
        var count = message.Attachments.Count;
        var next = (((index + direction) % count) + count) % count;

        this.trail[^1] = (content, messageName, message, next);
        this.Reset();
    }

    // The message's bytes were kept when it was opened, so it shows again without a load.
    private void BackToMessage()
    {
        var message = this.trail[^1].Content;

        this.trail.RemoveAt(this.trail.Count - 1);
        this.Reset(this.trail.Count == 0 ? message : null);
    }

    private async Task DownloadAttachment(DataMessageAttachment attachment)
    {
        await using var content = new MemoryStream(attachment.Content, writable: false);

        await this.BrowserFiles.DownloadContent(attachment.Name, content, CancellationToken.None);
    }
}
