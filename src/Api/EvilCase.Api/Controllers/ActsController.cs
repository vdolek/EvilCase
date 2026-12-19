using System.Diagnostics;
using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Acts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api")]
public class ActsController : ControllerBase
{
    [HttpGet("acts")]
    public async Task<ActListResponse> ListActs([FromServices] IActReader acts, [FromQuery] ActListRequest request, CancellationToken token)
    {
        return await acts.ListActs(request, token);
    }

    [HttpPost("acts")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ActListItem>> CreateAct(
        [FromServices] IActWriter writer, [FromBody] CreateActRequest request, CancellationToken token)
    {
        var result = await writer.CreateAct(request, token);

        return result switch
        {
            ActListItem created => this.CreatedAtAction(nameof(this.GetAct), new { actId = created.ActId }, created),
            ActCreateFailure failure => this.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    [HttpGet("acts/{actId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ActDetail>> GetAct([FromServices] IActReader acts, [FromRoute] Guid actId, CancellationToken token)
    {
        var act = await acts.GetActDetail(actId, token);

        return act is null
            ? this.Problem(statusCode: StatusCodes.Status404NotFound, title: ActProblems.NotFound)
            : this.Ok(act);
    }

    [HttpPut("acts/{actId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> EditAct(
        [FromServices] IActWriter writer, [FromRoute] Guid actId, [FromBody] ActEditRequest request, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.UpdateAct(actId, request, token)));
    }

    [HttpPut("acts/{actId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> SetActStatus(
        [FromServices] IActWriter writer, [FromRoute] Guid actId, [FromBody] ActStatusRequest request, CancellationToken token)
    {
        var outcome = await writer.SetActStatus(actId, request, token);

        return outcome switch
        {
            ActStatusOutcome.Updated => this.NoContent(),
            ActStatusOutcome.NotFound => this.Problem(statusCode: StatusCodes.Status404NotFound, title: ActProblems.NotFound),
            _ => throw new UnreachableException(),
        };
    }

    [HttpDelete("acts/{actId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteAct([FromServices] IActWriter writer, [FromRoute] Guid actId, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.DeleteAct(actId, token), ActProblems.NotFound));
    }
}
