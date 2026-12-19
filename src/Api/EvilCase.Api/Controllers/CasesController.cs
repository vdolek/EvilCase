using System.Diagnostics;
using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Cases;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api/cases")]
public class CasesController : ControllerBase
{
    [HttpGet("")]
    public async Task<CaseListResponse> ListCases([FromServices] ICaseReader cases, [FromQuery] CaseListRequest request, CancellationToken token)
    {
        return await cases.ListCases(request, token);
    }

    [HttpGet("counts")]
    public async Task<CaseStatusCounts> CountCases([FromServices] ICaseReader cases, CancellationToken token)
    {
        return await cases.CountCasesByStatus(token);
    }

    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CaseListItem>> CreateCase([FromServices] ICaseWriter writer, [FromBody] CreateCaseRequest request, CancellationToken token)
    {
        var result = await writer.CreateCase(request, token);

        return result switch
        {
            CaseListItem created => this.CreatedAtAction(nameof(this.GetCase), new { caseId = created.CaseId }, created),
            CaseCreateFailure failure => this.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    [HttpGet("{caseId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CaseDetail>> GetCase([FromServices] ICaseReader cases, [FromRoute] Guid caseId, CancellationToken token)
    {
        var @case = await cases.GetCaseDetail(caseId, token);

        return @case is null
            ? this.Problem(statusCode: StatusCodes.Status404NotFound, title: CaseProblems.NotFound)
            : this.Ok(@case);
    }

    [HttpGet("{caseId:guid}/file-tree")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CaseFileTree>> GetCaseFileTree([FromServices] ICaseReader cases, [FromRoute] Guid caseId, CancellationToken token)
    {
        var tree = await cases.GetCaseFileTree(caseId, token);

        return tree is null
            ? this.Problem(statusCode: StatusCodes.Status404NotFound, title: CaseProblems.NotFound)
            : this.Ok(tree);
    }

    [HttpPut("{caseId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> EditCase([FromServices] ICaseWriter writer, [FromRoute] Guid caseId, [FromBody] CaseEditRequest request, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.UpdateCase(caseId, request, token)));
    }

    [HttpDelete("{caseId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteCase([FromServices] ICaseWriter writer, [FromRoute] Guid caseId, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.DeleteCase(caseId, token), CaseProblems.NotFound));
    }
}
