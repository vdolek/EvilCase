using System.Net;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Labels;
using Microsoft.AspNetCore.Components;

namespace EvilBrains.EvilCase.App.Components;

/// <summary>
/// The label save that the case and the act detail share.
/// </summary>
public abstract class LabeledDetailPage<TDetail> : DetailPage<TDetail>
    where TDetail : class
{
    [Inject]
    private ILogger<LabeledDetailPage<TDetail>> Logger { get; set; } = null!;

    private Task labelsWrite = Task.CompletedTask;

    protected string? LabelsError { get; private set; }

    protected abstract string GoneText { get; }

    protected abstract Task StoreLabels(TDetail detail, LabelAssignmentRequest request);

    protected abstract TDetail WithLabels(TDetail detail, IReadOnlyList<LabelItem> labels);

    protected override async Task Load()
    {
        this.LabelsError = null;

        await base.Load();
    }

    protected async Task SaveLabels(IReadOnlyList<LabelItem> labels)
    {
        // The page shows the change at once; the writes follow one after another, each to the detail it was made on.
        var detail = this.Detail!;
        var previous = this.labelsWrite;
        var written = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        this.labelsWrite = written.Task;
        this.LabelsError = null;
        this.Detail = this.WithLabels(detail, labels);

        try
        {
            await previous;
            await this.StoreLabels(detail, new LabelAssignmentRequest { LabelIds = [.. labels.Select(static label => label.LabelId)] });
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            this.LabelsError = this.GoneText;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            this.Logger.LogWarning(exception, "Saving the labels failed");

            await this.Load();

            this.LabelsError = "Štítky se nepodařilo uložit. Zkuste to za chvíli znovu.";
        }
        finally
        {
            written.SetResult();
        }
    }
}
