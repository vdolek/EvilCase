using System.ComponentModel;
using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Acts;
using EvilBrains.EvilCase.Business.Labels;
using ModelContextProtocol.Server;

namespace EvilBrains.EvilCase.Api.Mcp;

[McpServerToolType]
internal static class ActTools
{
    [McpServerTool(Name = "list_acts", ReadOnly = true, OpenWorld = false)]
    [Description(
        "Lists the acts (úkony), one page at a time, with the total count the filter leaves. take (1-100) is required, skip "
            + "starts at 0. caseId keeps the acts of one case; caseStatus narrows to acts of cases in that state (All by default); "
            + "search matches the act number and title; from and to bound the act date; contactId, direction, status (All, None "
            + "for acts without a status, InProgress, Sent) and labelIds (every label named) narrow further.")]
    public static async Task<ActListResponse> ListActs(IActReader acts, [Description("Paging, order and filters.")] ActListRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        return await acts.ListActs(request, token);
    }

    [McpServerTool(Name = "get_act", ReadOnly = true, OpenWorld = false)]
    [Description("Reads one act with its case, contact, labels and the timeline of its case.")]
    public static async Task<ActDetail> GetAct(IActReader acts, [Description("The act.")] Guid actId, CancellationToken token)
    {
        return await acts.GetActDetail(actId, token) ?? throw McpProblem.Of(ActProblems.NotFound);
    }

    [McpServerTool(Name = "create_act", Destructive = false, OpenWorld = false)]
    [Description(
        "Creates an act on a case; its act number is issued from date. title is required (at most 256 characters), description "
            + "at most 4000. direction and contactId come together or not at all. status (InProgress or Sent) is optional. "
            + "Returns the new act.")]
    public static async Task<ActListItem> CreateAct(IActWriter writer, [Description("The new act.")] CreateActRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        var result = await writer.CreateAct(request, token);

        return result switch
        {
            ActListItem created => created,
            ActCreateFailure failure => throw McpProblem.Of(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    [McpServerTool(Name = "update_act", Destructive = false, OpenWorld = false)]
    [Description(
        "Replaces every field of an act; read it with get_act first. actNumber must read <case-number>/yyyyMMdd-nnn and stay "
            + "unique; title is required (at most 256 characters), description at most 4000, externalActNumber at most 128. "
            + "direction and contactId come together or not at all. status is InProgress, Sent or null for none; Sent marks "
            + "the act as sent. labelIds is the whole set the act carries afterwards.")]
    public static async Task<string> UpdateAct(
        IActWriter writer, [Description("The act.")] Guid actId, [Description("The act's new fields.")] ActEditRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        return McpProblem.Answer(OutcomeProblems.Of(await writer.UpdateAct(actId, request, token)), "The act was updated.");
    }

    [McpServerTool(Name = "delete_act", Destructive = true, OpenWorld = false)]
    [Description("Deletes an act with its files and comments. Cannot be undone.")]
    public static async Task<string> DeleteAct(IActWriter writer, [Description("The act.")] Guid actId, CancellationToken token)
    {
        return McpProblem.Answer(OutcomeProblems.Of(await writer.DeleteAct(actId, token), ActProblems.NotFound), "The act was deleted.");
    }

    [McpServerTool(Name = "set_act_labels", Destructive = false, OpenWorld = false)]
    [Description("Sets the labels an act carries: labelIds is the whole set afterwards, a label left out is taken off.")]
    public static async Task<string> SetActLabels(
        ILabelAssignmentWriter writer, [Description("The act.")] Guid actId, [Description("The labels.")] LabelAssignmentRequest request, CancellationToken token)
    {
        var outcome = await writer.SetActLabels(actId, request, token);

        return McpProblem.Answer(OutcomeProblems.Of(outcome, ActProblems.NotFound), "The labels of the act were set.");
    }
}
