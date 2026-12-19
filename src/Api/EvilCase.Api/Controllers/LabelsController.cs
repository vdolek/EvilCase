using System.Diagnostics;
using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Labels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api/labels")]
public class LabelsController : ControllerBase
{
    [HttpGet("")]
    public async Task<LabelListResponse> ListLabels([FromServices] ILabelReader labels, CancellationToken token)
    {
        var items = await labels.ListLabels(token);

        return new LabelListResponse { Items = items };
    }

    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LabelItem>> CreateLabel([FromServices] ILabelWriter writer, [FromBody] LabelEditRequest request, CancellationToken token)
    {
        var result = await writer.CreateLabel(request, token);

        return result switch
        {
            LabelItem created => this.StatusCode(StatusCodes.Status201Created, created),
            LabelCreateFailure failure => this.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    [HttpPut("{labelId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> EditLabel(
        [FromServices] ILabelWriter writer, [FromRoute] Guid labelId, [FromBody] LabelEditRequest request, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.UpdateLabel(labelId, request, token)));
    }

    [HttpDelete("{labelId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteLabel([FromServices] ILabelWriter writer, [FromRoute] Guid labelId, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.DeleteLabel(labelId, token), LabelProblems.NotFound));
    }
}
