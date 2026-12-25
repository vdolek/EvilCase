using System.Net;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.App.Clipboard;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.App.Components;

/// <summary>
/// The load and link copy that the detail pages share.
/// </summary>
public abstract class DetailPage<TDetail> : ComponentBase
    where TDetail : class
{
    [Inject]
    protected NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private ILogger<DetailPage<TDetail>> Logger { get; set; } = null!;

    [Inject]
    private IClipboardWriter Clipboard { get; set; } = null!;

    protected TDetail? Detail { get; set; }

    protected bool NotFound { get; private set; }

    protected string? Failure { get; private set; }

    protected string? Announcement { get; private set; }

    protected abstract string LoadFailedText { get; }

    protected abstract string LinkCopiedText { get; }

    protected abstract string LinkPath { get; }

    protected abstract Task<TDetail> Fetch();

    protected override async Task OnParametersSetAsync()
    {
        await this.Load();
    }

    protected virtual async Task Load()
    {
        this.Announcement = null;
        this.NotFound = false;
        this.Failure = null;
        this.Detail = null;

        try
        {
            this.Detail = await this.Fetch();
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            this.NotFound = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            this.Logger.LogWarning(exception, "Loading the detail failed");

            this.Failure = this.LoadFailedText;
        }
    }

    protected async Task CopyLink()
    {
        var link = this.Navigation.ToAbsoluteUri(this.LinkPath).AbsoluteUri;

        try
        {
            await this.Clipboard.WriteText(link, CancellationToken.None);

            this.Announcement = this.LinkCopiedText;
        }
        catch (JSException exception)
        {
            this.Logger.LogWarning(exception, "Copying the link failed");
        }
    }
}
