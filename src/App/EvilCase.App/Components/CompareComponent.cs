using EvilBrains.EvilCase.App.Files;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.App.Components;

/// <summary>
/// A read-only compare of two texts the compare's script shows in <see cref="Host"/>: it opens after the first render,
/// steps between the changes, searches and closes.
/// </summary>
public abstract class CompareComponent : ComponentBase, IAsyncDisposable
{
    private readonly CancellationTokenSource cancel = new();

    private DotNetObjectReference<CompareComponent>? self;

    private bool opened;

    /// <summary>
    /// The older text, the left one side by side.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public required string Older { get; set; }

    [Parameter]
    [EditorRequired]
    public required string Newer { get; set; }

    /// <summary>
    /// The names of the older, the newer and the one-column text for assistive technology. Fixed for the compare's life.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public required IReadOnlyList<string> Labels { get; set; }

    /// <summary>
    /// Whether the texts show in one column; a narrow screen always shows them so.
    /// </summary>
    [Parameter]
    public bool Unified { get; set; }

    [Parameter]
    public EventCallback<bool> UnifiedChanged { get; set; }

    /// <summary>
    /// What stands above the texts, such as the choice of the versions.
    /// </summary>
    [Parameter]
    public RenderFragment? Versions { get; set; }

    /// <summary>
    /// Raised when the compare's script did not start.
    /// </summary>
    [Parameter]
    public EventCallback OnUnavailable { get; set; }

    [Inject]
    internal ITextCompares Compares { get; set; } = null!;

    [Inject]
    protected ILogger<CompareComponent> Logger { get; set; } = null!;

    protected ElementReference Host { get; set; }

    protected ToolbarSearch? SearchBox { get; set; }

    /// <summary>
    /// The changes shown; null until the compare opened.
    /// </summary>
    protected CompareView? View { get; set; }

    protected bool Ready => this.View is not null;

    /// <summary>
    /// The search that hears of the matches and of Ctrl+F.
    /// </summary>
    protected virtual ToolbarSearch? Searching => this.SearchBox;

    [JSInvokable]
    public void NotifyMatches(int current, int total)
    {
        this.Searching?.MatchesChanged(current, total, pending: false);
    }

    /// <summary>
    /// Ctrl+F or Cmd+F in a text.
    /// </summary>
    [JSInvokable]
    public async Task NotifyFind()
    {
        if (this.Searching is { } searching)
            await searching.Focus();
    }

    /// <summary>
    /// Highlights every match of the query in the texts shown and scrolls to the one the search names.
    /// </summary>
    public async Task Search(PreviewSearch search)
    {
        await this.Compares.FindInCompare(this.Host, search.Query, search.Find);
    }

    public async ValueTask DisposeAsync()
    {
        await this.cancel.CancelAsync();

        if (this.opened)
        {
            try
            {
                await this.Compares.CloseCompare(this.Host);
            }
            catch (JSException exception)
            {
                this.Logger.LogInformation(exception, "The compare was already gone");
            }
        }

        this.self?.Dispose();
        this.cancel.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Opens the compare in <see cref="Host"/> and answers its changes.
    /// </summary>
    protected abstract Task<CompareView> Open(DotNetObjectReference<CompareComponent> owner);

    /// <summary>
    /// Runs once the opened compare rendered.
    /// </summary>
    protected virtual Task OnOpened(CompareView shown)
    {
        return Task.CompletedTask;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        this.self = DotNetObjectReference.Create(this);

        // Set first: a close while the texts format stops the formatting.
        this.opened = true;

        try
        {
            var shown = await this.Open(this.self);

            if (this.cancel.IsCancellationRequested)
            {
                await this.Compares.CloseCompare(this.Host);

                return;
            }

            this.View = shown;
            this.StateHasChanged();

            await this.OnOpened(shown);
        }
        catch (JSException exception)
        {
            this.Logger.LogWarning(exception, "The compare did not start");

            if (!this.cancel.IsCancellationRequested)
                await this.OnUnavailable.InvokeAsync();
        }
    }

    protected async Task Step(bool previous)
    {
        await this.Compares.StepCompareChange(this.Host, previous);
    }

    protected static string Pressed(bool value)
    {
        return value ? "true" : "false";
    }
}
