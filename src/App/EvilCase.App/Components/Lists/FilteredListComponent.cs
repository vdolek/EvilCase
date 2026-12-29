using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.Api.Contract.Lists;

namespace EvilBrains.EvilCase.App.Components.Lists;

public abstract class FilteredListComponent<TSortRequest> : ListComponent<TSortRequest>
    where TSortRequest : ListRequest
{
    protected DateOnly? From { get; private set; }

    protected DateOnly? To { get; private set; }

    protected IReadOnlyList<LabelItem> SelectedLabels { get; private set; } = [];

    protected IReadOnlyList<Guid> LabelIds => [.. this.SelectedLabels.Select(static label => label.LabelId)];

    protected int ActiveFilterCount => (this.From is null ? 0 : 1) + (this.To is null ? 0 : 1) + this.SelectedLabels.Count;

    protected async Task OnFromInput(DateOnly? from)
    {
        this.From = from;

        await this.ReloadFirstPage();
    }

    protected async Task OnToInput(DateOnly? to)
    {
        this.To = to;

        await this.ReloadFirstPage();
    }

    protected async Task OnLabelsChanged(IReadOnlyList<LabelItem> labels)
    {
        this.SelectedLabels = labels;

        await this.ReloadFirstPage();
    }

    protected async Task ClearFilters()
    {
        this.From = null;
        this.To = null;
        this.SelectedLabels = [];

        await this.ReloadFirstPage();
    }
}
