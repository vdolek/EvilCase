using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Contract.Comments;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Comments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api/cases/{caseId:guid}/comments")]
public class CaseCommentsController : ControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentListResponse>> ListCaseComments(
        [FromServices] ICommentReader comments, [FromRoute] Guid caseId, CancellationToken token)
    {
        var items = await comments.ListCaseComments(caseId, token);

        return items is null
            ? this.Problem(statusCode: StatusCodes.Status404NotFound, title: CaseProblems.NotFound)
            : this.Ok(new CommentListResponse { Items = items });
    }

    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> AddCaseComment(
        [FromServices] ICommentWriter writer, [FromRoute] Guid caseId, [FromBody] CommentEditRequest request, CancellationToken token)
    {
        var outcome = await writer.AddCaseComment(caseId, request, token);

        return this.Answer(OutcomeProblems.Of(outcome, CaseProblems.NotFound));
    }

    [HttpPut("{commentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> EditCaseComment(
        [FromServices] ICommentWriter writer, [FromRoute] Guid caseId, [FromRoute] Guid commentId, [FromBody] CommentEditRequest request, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.UpdateCaseComment(caseId, commentId, request, token)));
    }

    [HttpDelete("{commentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteCaseComment(
        [FromServices] ICommentWriter writer, [FromRoute] Guid caseId, [FromRoute] Guid commentId, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.DeleteCaseComment(caseId, commentId, token)));
    }
}
