using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Components.Ec;
using EvilBrains.EvilCase.App.Icons;
using EvilBrains.EvilCase.App.Models;
using Microsoft.AspNetCore.Components;

namespace EvilBrains.EvilCase.App.Components;

public partial class FilePreviewModal
{
    private bool renaming;

    // The signature whose signed revision of the PDF shows instead of the whole version; another file or version shows the whole one.
    private int? signedRevision;

    private async Task DownloadShown(FileListItem file)
    {
        if (this.ShownAttachment is { } attachment)
            await this.DownloadAttachment(attachment);
        else if (this.contentPreview?.SignedContentName is not null)
            await this.contentPreview.DownloadSignedContent();
        else
            await this.DownloadStored(file);
    }

    // An older version and a signed revision are saved under the file's name by the same request the preview makes.
    private async Task DownloadStored(FileListItem file)
    {
        if (this.signedRevision is { } revision)
            await this.BrowserFiles.DownloadFileSignedRevision(file.FileId, this.OlderVersion, revision, file.FileName, CancellationToken.None);
        else if (this.OlderVersion is { } number)
            await this.BrowserFiles.DownloadFile(file.FileId, number, file.FileName, CancellationToken.None);
        else
            await this.OnDownload.InvokeAsync(file);
    }

    private void ShowSignedRevision(int? number)
    {
        this.signedRevision = number;
        this.Reset();
    }

    // The file's menu: in the toolbar below lg with Verze and Porovnat, which the header carries as buttons above lg.
    private List<EcMenuItem> MoreActions(FileListItem file, bool compact)
    {
        var actions = new List<EcMenuItem>();

        if (this.EditAction() is { } edit)
            actions.Add(edit);

        if (!this.uploadingVersion)
            actions.Add(new EcMenuItem { Text = "Nahrát novou verzi", Icon = AppIcons.Upload, OnSelect = EventCallback.Factory.Create(this, this.PickVersion) });

        if (compact)
            actions.AddRange(this.HistoryActions(file));

        actions.Add(new EcMenuItem { Text = "Přejmenovat", Icon = AppIcons.Pencil, OnSelect = EventCallback.Factory.Create(this, this.StartRename) });
        actions.AddRange(this.TextActions());

        if (this.contentPreview?.SignedContentName is not null)
        {
            var extension = Path.GetExtension(file.FileName);

            actions.Add(new EcMenuItem { Text = $"Stáhnout {extension}", Icon = AppIcons.Download, OnSelect = EventCallback.Factory.Create(this, async () => await this.DownloadStored(file)) });
        }

        if (this.OnDelete.HasDelegate)
        {
            actions.Add(new EcMenuItem
            {
                Text = "Smazat",
                Icon = AppIcons.Trash,
                OnSelect = EventCallback.Factory.Create(this, async () => await this.OnDelete.InvokeAsync(file)),
                Danger = true,
                DividerBefore = true,
            });
        }

        return actions;
    }

    private List<EcMenuItem> AttachmentActions(FileListItem file, bool compact)
    {
        return
        [
            .. this.EditAction() is { } edit ? [edit] : Array.Empty<EcMenuItem>(),
            .. compact ? this.HistoryActions(file) : [],
            .. this.TextActions(),
        ];
    }

    private EcMenuItem? EditAction()
    {
        return this.CanEdit
            ? new EcMenuItem { Text = this.OnText && this.currentText is null ? "Napsat text" : "Upravit", Icon = AppIcons.Edit, OnSelect = EventCallback.Factory.Create(this, this.StartEdit) }
            : null;
    }

    // Verze and Porovnat below lg, where two previews do not fit side by side.
    private List<EcMenuItem> HistoryActions(FileListItem file)
    {
        var actions = new List<EcMenuItem>();
        var shown = this.Shown;

        if (shown.Count < 2)
            return actions;

        if (shown.Older is null)
            actions.Add(new EcMenuItem { Text = string.Create(CultureInfo.CurrentCulture, $"Verze ({shown.Count})"), Icon = AppIcons.Clock, OnSelect = EventCallback.Factory.Create(this, this.ToggleVersions) });

        if (shown.OfTranscript || FileTypeDisplay.ComparesByContent(file.FileName))
            actions.Add(new EcMenuItem { Text = "Porovnat", Icon = AppIcons.Compare, OnSelect = EventCallback.Factory.Create(this, () => this.StartCompare(file)) });

        return actions;
    }

    private async Task MarkMain(FileListItem file, bool main)
    {
        this.versionFailure = await this.ChangeMain!(file, main);
    }

    private async Task Step(int direction)
    {
        var count = this.Files.Count;
        var next = this.Files[(((this.Position + direction) % count) + count) % count];

        await this.FileIdChanged.InvokeAsync(next.FileId);
    }

    private async Task OpenFile(Guid fileId)
    {
        await this.FileIdChanged.InvokeAsync(fileId);
    }

    private void StartRename()
    {
        this.renaming = true;
    }

    private void CancelRename()
    {
        this.renaming = false;
    }

    private async Task Renamed()
    {
        this.renaming = false;

        await this.OnRenamed.InvokeAsync();
    }
}
