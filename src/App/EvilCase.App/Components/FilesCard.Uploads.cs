using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Files;
using Microsoft.AspNetCore.Components.Forms;

namespace EvilBrains.EvilCase.App.Components;

public partial class FilesCard
{
    private int uploadIndex;

    private int uploadTotal;

    private string uploadName = "";

    private int uploadRound;

    /// <summary>
    /// The input whose batch is uploading.
    /// </summary>
    private int? busyRound;

    private InputFile? versionInput;

    private FileListItem? versionTarget;

    private bool Uploading => this.State.Busy;

    private async Task OnFilesSelected(InputFileChangeEventArgs args)
    {
        if (this.Uploading)
        {
            if (args.FileCount == 0)
                return;

            if (!this.State.Failures.Contains(FilesCardState.WaitForUpload))
                this.State.Failures.Add(FilesCardState.WaitForUpload);

            this.uploadRound++;

            return;
        }

        this.busyRound = this.uploadRound++;
        this.State.UploadStarted();
        this.State.Failures.Clear();
        this.State.Notices.Clear();
        this.uploadIndex = 0;
        this.uploadTotal = args.FileCount;

        try
        {
            await FileBatchUploader.Run(
                args,
                this.State.UploadFile,
                this.State.Failures,
                (index, name) =>
                {
                    this.uploadIndex = index;
                    this.uploadName = name;
                    this.StateHasChanged();
                },
                result => this.State.Record(result),
                this.Logger);
        }
        finally
        {
            this.busyRound = null;
            this.State.UploadEnded();
            this.uploadTotal = 0;
        }

        await this.ReloadFiles();
    }

    private async Task PickVersion(FileListItem file)
    {
        this.versionTarget = file;

        await this.BrowserFiles.PickFile(this.versionInput!.Element!.Value, CancellationToken.None);
    }

    private async Task OnVersionSelected(InputFileChangeEventArgs args)
    {
        if (args.FileCount == 0 || this.versionTarget is not { } file)
            return;

        var (failure, _) = await this.modals!.UploadVersion(file, args.File);

        if (failure is not null && !this.State.Failures.Contains(failure))
            this.State.Failures.Add(failure);
    }

    // The card shows a version upload of its modals or its own row as a one-file batch.
    private void VersionUploading(string? fileName)
    {
        this.uploadIndex = 1;
        this.uploadTotal = fileName is null ? 0 : 1;
        this.uploadName = fileName ?? "";
    }
}
