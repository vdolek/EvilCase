using System.ComponentModel;
using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Labels;
using ModelContextProtocol.Server;

namespace EvilBrains.EvilCase.Api.Mcp;

[McpServerToolType]
internal static class LabelTools
{
    [McpServerTool(Name = "list_labels", ReadOnly = true, OpenWorld = false)]
    [Description("Lists every label of the tenant with how many cases and acts carry it. set_case_labels and set_act_labels assign them.")]
    public static async Task<LabelListResponse> ListLabels(ILabelReader labels, CancellationToken token)
    {
        return new LabelListResponse { Items = await labels.ListLabels(token) };
    }

    [McpServerTool(Name = "create_label", Destructive = false, OpenWorld = false)]
    [Description("Creates a label. name is required, at most 64 characters, and unique in the tenant. Returns the new label.")]
    public static async Task<LabelItem> CreateLabel(ILabelWriter writer, [Description("The new label.")] LabelEditRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        var result = await writer.CreateLabel(request, token);

        return result switch
        {
            LabelItem created => created,
            LabelCreateFailure failure => throw McpProblem.Of(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    [McpServerTool(Name = "update_label", Destructive = false, OpenWorld = false)]
    [Description("Renames or recolours a label. name is required, at most 64 characters, and unique in the tenant.")]
    public static async Task<string> UpdateLabel(
        ILabelWriter writer, [Description("The label.")] Guid labelId, [Description("The label's new fields.")] LabelEditRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        return McpProblem.Answer(OutcomeProblems.Of(await writer.UpdateLabel(labelId, request, token)), "The label was updated.");
    }

    [McpServerTool(Name = "delete_label", Destructive = true, OpenWorld = false)]
    [Description("Deletes a label and takes it off every case and act that carries it. Cannot be undone.")]
    public static async Task<string> DeleteLabel(ILabelWriter writer, [Description("The label.")] Guid labelId, CancellationToken token)
    {
        return McpProblem.Answer(OutcomeProblems.Of(await writer.DeleteLabel(labelId, token), LabelProblems.NotFound), "The label was deleted.");
    }
}
