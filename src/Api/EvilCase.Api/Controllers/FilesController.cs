using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Files;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api/files/{fileId:guid}")]
public class FilesController : ControllerBase
{
    [HttpPut("")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> RenameFile([FromServices] IFileWriter writer, [FromRoute] Guid fileId, [FromBody] FileRenameRequest request, CancellationToken token)
    {
        var (fileName, problem) = FileNameProblem.Check(request.FileName);

        if (problem is not null)
            return this.Problem(problem);

        return this.Answer(OutcomeProblems.Of(await writer.RenameFile(fileId, fileName, token)));
    }

    [HttpDelete("")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteFile([FromServices] IFileWriter writer, [FromRoute] Guid fileId, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.DeleteFile(fileId, token), FileProblems.NotFound));
    }
}
