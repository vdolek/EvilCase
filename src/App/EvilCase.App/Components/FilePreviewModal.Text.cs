using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Components.Ec;
using EvilBrains.EvilCase.App.Icons;
using EvilBrains.EvilCase.App.Models;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.AspNetCore.Components;

namespace EvilBrains.EvilCase.App.Components;

public partial class FilePreviewModal
{
    // Text chosen; holds until the preview closes, also over a file that has no text to switch to.
    private bool textChosen;

    private FileTextView? textView;

    // What the texts of the version shown, its parts included, say; null until read and where nothing is to say.
    private FileTextListResponse? texts;

    private (Guid FileId, int Number, bool Flagged, bool Missing)? textsOf;

    private string? textFailure;

    // The flagged wording to take the flag from, once confirmed.
    private int? unflagging;

    // The path of the file shown inside the stored one, as the texts name it: a signed file's text is that of the document it carries.
    private string TextPart
    {
        get
        {
            var numbers = this.trail
                .Select(static opened => opened.Index + 1)
                .Concat(FileTextFormats.Of(this.ShownName) == FileTextFormat.SignedFile ? [1] : []);

            return string.Join('/', numbers.Select(static number => number.ToString(CultureInfo.InvariantCulture)));
        }
    }

    private string ShownName => this.ShownAttachment?.Name ?? this.Current!.FileName;

    private string TextName => this.contentPreview?.SignedContentName ?? FileTypeDisplay.SignedContentName(this.ShownName);

    // A text file is its own text.
    private bool HasText => FileTextFormats.Of(this.TextName) is not (FileTextFormat.None or FileTextFormat.PlainText);

    private bool OnText => this.textChosen && this.HasText;

    private bool ShowsText => this.OnText && this.compareStart is null;

    // A compare and an edit stay with what they began with.
    private bool IsHeld => this.compareStart is not null || this.editing is not null;

    private FileTextListItem? ShownText => this.texts?.Items.FirstOrDefault(item => string.Equals(item.Part, this.TextPart, StringComparison.Ordinal));

    // What the texts of the files the shown one carries say, by their index; a file answers for those inside it too.
    private (bool Flagged, bool Missing) TextMarks(int index)
    {
        if (this.texts is null)
            return default;

        var shown = this.TextPart;
        var part = string.Create(CultureInfo.InvariantCulture, $"{(shown.Length == 0 ? "" : shown + "/")}{index + 1}");
        var items = this.texts.Items
            .Where(item => string.Equals(item.Part, part, StringComparison.Ordinal) || item.Part.StartsWith(part + "/", StringComparison.Ordinal))
            .ToList();

        return (items.Exists(static item => item.FlagReason is not null), items.Exists(static item => item.IsTextMissing));
    }

    // Only the list says where a flag is or a text is missing, so a current version with neither asks for none.
    private async Task LoadTexts(FileListItem file)
    {
        var number = this.OlderVersion ?? file.Version;
        var wanted = (file.FileId, number, file.IsFlagged, file.IsTextMissing);

        if (this.textsOf == wanted)
            return;

        if ((this.textsOf?.FileId, this.textsOf?.Number) != (file.FileId, number))
            this.texts = null;

        this.textsOf = wanted;

        if (this.OlderVersion is null && !file.IsFlagged && !file.IsTextMissing)
        {
            this.texts = null;

            return;
        }

        try
        {
            var read = await this.FileTexts.ListFileTexts(file.FileId, number, CancellationToken.None);

            if (this.textsOf == wanted)
                this.texts = read;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            this.Logger.LogWarning(exception, "Loading the texts of file {FileId} failed", file.FileId);

            if (this.textsOf == wanted)
                this.texts = null;
        }
    }

    private RenderFragment? TextSwitch()
    {
        if (!this.HasText || this.IsHeld)
            return null;

        return builder =>
        {
            builder.OpenComponent<PreviewSwitch>(0);
            builder.AddComponentParameter(1, nameof(PreviewSwitch.Text), this.textChosen);
            builder.AddComponentParameter(2, nameof(PreviewSwitch.OnSwitch), EventCallback.Factory.Create<bool>(this, this.SwitchText));
            builder.CloseComponent();
        };
    }

    private void SwitchText(bool text)
    {
        this.textChosen = text;
        this.textFailure = null;
        this.versionFailure = null;
        this.versionsOpen = false;
        this.olderText = null;
    }

    // The text is made of the current version only. A PDF and an image go to the model chosen here, whatever the settings say.
    private List<EcMenuItem> TextActions()
    {
        if (!this.HasText || this.IsHeld || this.OlderVersion is not null)
            return [];

        return FileTextFormats.IsForModel(this.TextName)
            ? [this.TextAction("Přepsat text silným modelem", AiModelTier.Strong), this.TextAction("Přepsat text rychlým modelem", AiModelTier.Fast)]
            : [this.TextAction("Přepsat text", model: null)];
    }

    private EcMenuItem TextAction(string text, AiModelTier? model)
    {
        return new EcMenuItem { Text = text, Icon = AppIcons.Refresh, OnSelect = EventCallback.Factory.Create(this, async () => await this.RequestText(model, page: null)) };
    }

    private async Task RequestText(AiModelTier? model, int? page)
    {
        var key = this.shownKey;

        this.textFailure = null;
        this.textChosen = true;
        this.olderText = null;

        string? failure = null;

        try
        {
            await this.FileTexts.RequestFileText(this.FileId, this.TextPart, model, page, CancellationToken.None);
        }
        catch (ApiException exception)
        {
            this.Logger.LogInformation(exception, "The text of file {FileId} was not asked for", this.FileId);

            failure = FileTextDisplay.RequestFailure(exception);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            this.Logger.LogWarning(exception, "Asking for the text of file {FileId} failed", this.FileId);

            failure = "Přepis se nepodařilo spustit. Zkuste to za chvíli znovu.";
        }

        // Another file shows by now.
        if (key != this.shownKey)
            return;

        this.textFailure = failure;

        if (this.textView is not null)
            await this.textView.Reload();
    }

    private async Task RemoveFlag(int textVersion, CancellationToken token)
    {
        await this.FileTexts.RemoveFileTextFlag(this.FileId, this.TextPart, textVersion, token);
    }

    private async Task FlagRemoved()
    {
        this.unflagging = null;

        if (this.textView is not null)
            await this.textView.Reload();

        await this.TextChanged();
    }

    // The marks of the file list and of the files inside follow the text.
    private async Task TextChanged()
    {
        this.textsOf = null;

        await this.OnTextChanged.InvokeAsync();

        if (this.Current is { } file)
            await this.LoadTexts(file);
    }
}
