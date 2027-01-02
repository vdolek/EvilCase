using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.AspNetCore.Authorization;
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
        [FromQuery] string? part,
        [FromQuery] int? textVersion,
        [FromQuery] int page = 1,
        CancellationToken token = default)
    {
        var result = await texts.ReadFileText(fileId, version, part ?? "", textVersion, page, token);

        return result switch
        {
            FileTextPage text => this.Ok(text),
            FileTextFailure failure => this.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The file itself first, then the files it carries, such as the attachments of a data message.
    /// </summary>
    [HttpGet("parts")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FileTextListResponse>> ListFileTexts(
        [FromServices] IFileTextReader texts, [FromRoute] Guid fileId, [FromQuery] int? version, CancellationToken token)
    {
        return await texts.ListFileTexts(fileId, version, token) is { } list
            ? this.Ok(list)
            : this.Problem(ApiProblem.NotFound(FileProblems.NotFound));
    }

    /// <summary>
    /// The text is made on the background; GET says when it is there. A PDF and an image go to the model of the tier, the one
    /// of the settings where none is named; page is the only page of a PDF to make again. Any other file needs no model and
    /// ignores it.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> RequestFileText(
        [FromServices] IFileTextWriter texts,
        [FromRoute] Guid fileId,
        [FromQuery] string? part,
        [FromQuery] AiModelTier? model,
        [FromQuery] int? page,
        CancellationToken token)
    {
        var problem = OutcomeProblems.Of(await texts.RequestFileText(fileId, part ?? "", model, page, token));

        return problem is null ? this.Accepted() : this.Problem(problem);
    }

    /// <summary>
    /// The text becomes the current wording of the current file version. Where version names another one, nothing is stored.
    /// </summary>
    [HttpPut("")]
    [RequestSizeLimit(FileLimits.MaxTextRequestBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<FileTextVersionItem>> WriteFileText(
        [FromServices] IFileTextWriter texts,
        [FromRoute] Guid fileId,
        [FromQuery] int? version,
        [FromQuery] string? part,
        [FromBody] FileTextWriteRequest request,
        CancellationToken token)
    {
        return this.Answer(fileId, part, await texts.WriteFileText(fileId, version, part ?? "", request.Text, this.User.TextSource(), token));
    }

    [HttpGet("versions")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FileTextVersionListResponse>> ListFileTextVersions(
        [FromServices] IFileTextReader texts, [FromRoute] Guid fileId, [FromQuery] int? version, [FromQuery] string? part, CancellationToken token)
    {
        var result = await texts.ListFileTextVersions(fileId, version, part ?? "", token);

        return result switch
        {
            FileTextVersionListResponse list => this.Ok(list),
            FileTextFailure failure => this.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The wording of the number becomes the current one of the current file version again. Where version names another one,
    /// nothing is stored.
    /// </summary>
    [HttpPost("versions/{number:int}/restore")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FileTextVersionItem>> RestoreFileText(
        [FromServices] IFileTextWriter texts, [FromRoute] Guid fileId, [FromRoute] int number, [FromQuery] int? version, [FromQuery] string? part, CancellationToken token)
    {
        return this.Answer(fileId, part, await texts.RestoreFileText(fileId, version, part ?? "", number, token));
    }

    /// <summary>
    /// Takes the flag for instructions meant for an AI away from the current text of the current file version: a false alarm. textVersion is
    /// the number of that text; where a newer one came since, nothing is found.
    /// </summary>
    [HttpDelete("flag")]
    [Authorize(SignedInUserPolicy.Name)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RemoveFileTextFlag(
        [FromServices] IFileTextWriter texts, [FromRoute] Guid fileId, [FromQuery] string? part, [FromQuery] int textVersion, CancellationToken token)
    {
        var problem = OutcomeProblems.Of(await texts.RemoveFlag(fileId, part ?? "", textVersion, token), FileProblems.FlagNotFound);

        return problem is null ? this.NoContent() : this.Problem(problem);
    }
}
