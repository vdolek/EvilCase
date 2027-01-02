using System.Text;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.App.Models;

namespace EvilBrains.EvilCase.App.Components;

public partial class FilePreviewModal
{
    // The number of the current version of the text shown; null where there is none or it is not read yet.
    private int? currentText;

    // The older version of the text shown instead of the current one.
    private int? olderText;

    private IReadOnlyList<PreviewVersion>? textVersions;

    private bool textVersionsFailed;

    // A new key reads the text anew.
    private int textKey;

    // The older version of the text that Vrátit se k této verzi asks to restore.
    private int? restoringText;

    // What Verze, Porovnat and Upravit work with: the versions of the stored file or, with Text chosen, those of the text,
    // which are only added, so the current number is their count.
    private PreviewHistory Shown
    {
        get
        {
            if (this.OnText)
                return new PreviewHistory(OfTranscript: true, this.textVersions, this.currentText ?? 0, this.currentText ?? 0, this.olderText);

            return this.trail.Count == 0 && this.Current is { } file
                ? new PreviewHistory(OfTranscript: false, this.versions, file.VersionCount, file.Version, this.OlderVersion)
                : PreviewHistory.None;
        }
    }

    // The text belongs to the current version of the file only, so an older one shows its text and its history read-only.
    private bool CanEditText => this.OlderVersion is null && this.olderText is null && this.textView?.Editable is not null;

    private Func<FileListItem, int?, CancellationToken, Task<Stream>> LoadShown => this.OnText ? this.LoadText : this.LoadContent;

    private async Task<Stream> LoadText(FileListItem file, int? number, CancellationToken token)
    {
        var first = await this.FileTexts.ReadFileText(file.FileId, this.OlderVersion ?? file.Version, this.TextPart, number ?? this.currentText, page: 1, token);

        return new MemoryStream(Encoding.UTF8.GetBytes(await this.FileTexts.ReadWhole(first, token)), writable: false);
    }

    private void ForgetTextHistory()
    {
        this.currentText = null;
        this.olderText = null;
        this.textVersions = null;
        this.textVersionsFailed = false;
        this.restoringText = null;
    }

    private async Task TextShown(FileTextView view)
    {
        if (view.TextVersion is not null || view.Page is not { } page)
            return;

        this.currentText = page.TextVersion?.Number;

        if (this.Current is { } file && this.currentText is { } number && this.textVersions?.Any(version => version.Number == number) != true)
            await this.LoadTextVersions(file);
    }

    private async Task LoadTextVersions(FileListItem file)
    {
        var key = this.shownKey;
        IReadOnlyList<PreviewVersion>? read = null;

        this.textVersionsFailed = false;

        try
        {
            var list = await this.FileTexts.ListFileTextVersions(file.FileId, this.OlderVersion ?? file.Version, this.TextPart, CancellationToken.None);

            read = [.. list.Items.Select(PreviewVersion.Of)];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            this.Logger.LogWarning(exception, "Loading the versions of the text of file {FileId} failed", file.FileId);
        }

        // Another file shows by now.
        if (key != this.shownKey)
            return;

        this.textVersions = read;
        this.textVersionsFailed = read is null;
    }

    private void SelectTextVersion(int number)
    {
        this.versionsOpen = true;
        this.olderText = number == this.currentText ? null : number;
    }

    private void ShowCurrentText()
    {
        this.olderText = null;
        this.versionsOpen = false;
        this.focusVersionsToggle = true;
    }

    private async Task RestoreText(int number, CancellationToken token)
    {
        await this.FileTexts.RestoreFileText(this.FileId, number, this.loadedNumber, this.TextPart, token);
    }

    private async Task TextRestored()
    {
        this.restoringText = null;
        this.ShowCurrentText();

        await this.TextStored();
    }

    // Answers the failure to show, or none.
    private async Task<string?> StoreText(FileListItem file, string text)
    {
        var pages = this.textView!.FormPages;

        try
        {
            await this.FileTexts.WriteFileText(file.FileId, this.loadedNumber, this.TextPart, new FileTextWriteRequest { Text = text }, CancellationToken.None);

            return null;
        }
        catch (ApiException exception)
        {
            this.Logger.LogInformation(exception, "The text of file {FileId} was not stored", file.FileId);

            return FileTextDisplay.SaveFailure(exception, text, pages);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            this.Logger.LogWarning(exception, "Storing the text of file {FileId} failed", file.FileId);

            return FileTextDisplay.NotSaved;
        }
    }

    private async Task TextStored()
    {
        this.textKey++;

        await this.TextChanged();
    }
}
