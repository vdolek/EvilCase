using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.App.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.App.Pages;

/// <summary>
/// The files the act is created with (SDD-010): the first is main, the main file names the act, and they
/// upload once the act exists.
/// </summary>
public partial class NewAct : IAsyncDisposable
{
    private const string FilesHint = "První soubor je hlavní; hvězdičkou to změníte. Soubory se nahrají při založení úkonu.";

    private readonly List<HeldFile> files = [];

    private int? mainFileId;

    // The title the main file gave; a title that differs from it is the user's own.
    private string prefilledTitle = "";

    private ElementReference filesZone;

    private ElementReference filesInput;

    // The drop zone element the listeners sit on; the form rendered again after a load is a new one.
    private string? attachedFilesZone;

    private InputFile? uploadInput;

    private TaskCompletionSource<InputFileChangeEventArgs>? uploadLoading;

    private int uploadIndex;

    private string? FilesDetail
    {
        get
        {
            if (this.files.Count == 0)
                return null;

            return $"{Plural.Text(this.files.Count, "soubor", "soubory", "souborů")} · {FileSizeDisplay.Text(this.files.Sum(static file => file.Size))}";
        }
    }

    private List<string> FileViolations
    {
        get
        {
            var violations = new List<string>();

            if (this.files.Count > FileBatchUploader.MaxBatchFiles)
                violations.Add($"Úkon lze založit nejvýše se {FileBatchUploader.MaxBatchFiles} soubory.");

            foreach (var file in this.files.Where(static file => file.Size > FileLimits.MaxUploadBytes))
                violations.Add($"{file.Name}: soubor je větší než {FileSizeDisplay.Text(FileLimits.MaxUploadBytes)}.");

            return violations;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await this.BrowserFiles.ReleaseFiles([.. this.files.Select(static file => file.Id)]);

        GC.SuppressFinalize(this);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The form, and with it the list, renders only once the case loads.
        if (this.filesZone.Id is null || string.Equals(this.filesZone.Id, this.attachedFilesZone, StringComparison.Ordinal))
            return;

        this.attachedFilesZone = this.filesZone.Id;

        await this.BrowserFiles.AttachDropZone(this.filesZone, CancellationToken.None);
    }

    private async Task PickFiles()
    {
        await this.BrowserFiles.PickFile(this.filesInput, CancellationToken.None);
    }

    private async Task FilesPicked()
    {
        await this.AddFiles(await this.BrowserFiles.HoldFiles(this.filesInput, CancellationToken.None));
    }

    // The first file of an empty list becomes main; a list that has files keeps its main file, or none.
    private async Task AddFiles(IReadOnlyList<HeldFile> added)
    {
        if (added.Count == 0)
            return;

        var first = this.files.Count == 0;

        this.files.AddRange(added);

        if (first)
            await this.SetMainFile(added[0]);
    }

    // Removing the main file makes the new first file main.
    private async Task RemoveFile(HeldFile file)
    {
        this.files.Remove(file);

        if (file.Id == this.mainFileId)
            await this.SetMainFile(this.files.FirstOrDefault());

        await this.BrowserFiles.ReleaseFiles([file.Id]);
    }

    // A new main file names the act, a received data message also prefills it; a field the user edited and no main file keep it.
    private async Task SetMainFile(HeldFile? file)
    {
        this.mainFileId = file?.Id;

        if (file is null)
            return;

        var message = await this.ReadDataMessage(file);

        // Another main file was chosen while this one was read.
        if (file.Id != this.mainFileId)
            return;

        var title = message is { Subject.Length: > 0 } ? message.Subject : Path.GetFileNameWithoutExtension(file.Name);

        this.PrefillTitle(title.Length == 0 ? file.Name : title);

        if (message is not null)
            this.PrefillFromDataMessage(message);
    }

    private void PrefillTitle(string title)
    {
        if (!string.Equals(this.model.Title, this.prefilledTitle, StringComparison.Ordinal))
            return;

        this.prefilledTitle = title;
        this.model.Title = title;
        this.editContext.NotifyFieldChanged(FieldIdentifier.Create(() => this.model.Title));
    }

    private void UploadLoaded(InputFileChangeEventArgs args)
    {
        this.uploadLoading?.TrySetResult(args);
    }

    // The files upload in the list's order; the server makes the first one main, so the form's choice is set after.
    private async Task UploadFiles(Guid actId)
    {
        var state = this.FilesStates.ForAct(actId);
        var uploaded = new FileUploadResult?[this.files.Count];
        var current = 0;

        this.uploadLoading = new TaskCompletionSource<InputFileChangeEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            await this.BrowserFiles.LoadHeldFiles(this.uploadInput!.Element!.Value, [.. this.files.Select(static file => file.Id)], CancellationToken.None);

            await FileBatchUploader.Run(
                await this.uploadLoading.Task,
                state.UploadFile,
                state.Failures,
                (index, _) =>
                {
                    current = index - 1;
                    this.uploadIndex = index;
                    this.StateHasChanged();
                },
                result =>
                {
                    uploaded[current] = result;
                    state.Record(result);
                },
                this.Logger);
        }
        catch (JSException exception)
        {
            this.Logger.LogWarning(exception, "Handing the files of the new act to the upload failed");

            state.Failures.Add("Soubory se nepodařilo nahrát. Nahrajte je znovu.");
        }

        var chosen = this.files.FindIndex(file => file.Id == this.mainFileId) is var index and >= 0 ? uploaded[index]?.File : null;
        var stored = uploaded.FirstOrDefault(static result => result?.File.IsMain == true)?.File;

        // No main file in the form, or a chosen one that failed to upload, leaves the act without one.
        var mainFailure = (chosen, stored) switch
        {
            ({ IsMain: false } main, _) => await state.ChangeMainFile(main, main: true, this.Logger),
            (null, { } main) => await state.ChangeMainFile(main, main: false, this.Logger),
            _ => null,
        };

        if (mainFailure is not null)
            state.Failures.Add(mainFailure);

        this.ActFileHandoff.HandUploaded(state);
    }
}
