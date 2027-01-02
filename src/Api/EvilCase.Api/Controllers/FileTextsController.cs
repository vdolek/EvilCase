using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Files.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api/files/{fileId:guid}/text")]
public class FileTextsController : ControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FileTextPage>> ReadFileText(
        [FromServices] IFileTextReader texts,
        [FromRoute] Guid fileId,
        [FromQuery] int? version,
        [FromQuery] int? textVersion,
        [FromQuery] int page = 1,
        CancellationToken token = default)
    {
        var result = await texts.ReadFileText(fileId, version, textVersion, page, token);

        return result switch
        {
            FileTextPage text => this.Ok(text),
            FileTextFailure failure => this.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The text is made on the background; GET says when it is there.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RequestFileText([FromServices] IFileTextWriter texts, [FromRoute] Guid fileId, CancellationToken token)
    {
        var problem = OutcomeProblems.Of(await texts.RequestFileText(fileId, token));

        return problem is null ? this.Accepted() : this.Problem(problem);
    }
}
