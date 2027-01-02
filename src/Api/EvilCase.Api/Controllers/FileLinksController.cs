using System.Diagnostics;
using System.Text;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Links;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

/// <summary>
/// Anonymous: the one-time link is the credential, and its use runs as the user and tenant that created it. No
/// [GenerateApiClient]: the MCP tools hand the link out, and the generator cannot express a byte stream.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route(FileLinkRoute.Template)]
public class FileLinksController : ControllerBase
{
    [HttpGet("")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DownloadLinkedFile(
        [FromServices] IFileLinkWriter links,
        [FromServices] IFileReader files,
        [FromServices] IUserContext userContext,
        [FromQuery(Name = FileLinkRoute.SecretParameter)] string secret,
        CancellationToken token)
    {
        if (await links.ConsumeFileLink(secret, token) is not ConsumedFileLink { Kind: FileLinkKind.Download or FileLinkKind.SignedRevisionDownload } link)
            return this.LinkNotFoundProblem();

        this.LogLink(link);

        using var entered = userContext.Enter(link.TenantId, link.UserId);

        var download = link switch
        {
            { Signature: { } signature } => await files.OpenFileSignedRevision(link.TargetId, link.Version, signature, token),
            { Part: { } part } => await files.OpenFilePart(link.TargetId, link.Version, part, token),
            _ => await files.OpenFileContent(link.TargetId, link.Version, token),
        };

        return download is null
            ? this.Problem(ApiProblem.NotFound(FileProblems.NotFound))
            : this.FileContent(download);
    }

    [HttpPut("")]
    [RequestSizeLimit(FileLimits.MaxUploadBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<FileListItem>> UploadLinkedFile(
        [FromServices] IFileLinkWriter links,
        [FromServices] IFileWriter writer,
        [FromServices] IUserContext userContext,
        [FromQuery(Name = FileLinkRoute.SecretParameter)] string secret,
        [FromQuery(Name = FileLinkRoute.FileNameParameter)] string fileName,
        CancellationToken token)
    {
        if (this.Request.ContentLength > FileLimits.MaxUploadBytes)
            return this.FileTooLargeProblem();

        var (storedName, problem) = FileNameProblem.Check(fileName);
        var mediaType = string.IsNullOrEmpty(this.Request.ContentType) ? null : this.Request.ContentType;

        if ((problem ?? FileUploadAnswer.MediaTypeProblem(mediaType)) is { } invalid)
            return this.Problem(invalid);

        if (await links.ConsumeFileLink(secret, token) is not ConsumedFileLink { Kind: FileLinkKind.ActUpload or FileLinkKind.VersionUpload } link)
            return this.LinkNotFoundProblem();

        this.LogLink(link);

        using var entered = userContext.Enter(link.TenantId, link.UserId);

        var upload = new FileUpload { FileName = storedName, MediaType = mediaType, Content = this.Request.Body, WithoutModel = link.WithoutModel };

        return link.Kind switch
        {
            FileLinkKind.ActUpload => this.Answer(await writer.UploadActFile(link.TargetId, upload, token)),
            FileLinkKind.VersionUpload => this.Answer(await writer.UploadFileVersion(link.TargetId, upload, token)),
            FileLinkKind.Download or FileLinkKind.SignedRevisionDownload or FileLinkKind.TextUpload => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The body is the text itself in UTF-8.
    /// </summary>
    [HttpPut("text")]
    [RequestSizeLimit(FileLimits.MaxTextBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<FileTextVersionItem>> UploadLinkedFileText(
        [FromServices] IFileLinkWriter links,
        [FromServices] IFileTextWriter texts,
        [FromServices] IUserContext userContext,
        [FromQuery(Name = FileLinkRoute.SecretParameter)] string secret,
        CancellationToken token)
    {
        if (this.Request.ContentLength > FileLimits.MaxTextBytes)
            return this.Problem(new ApiProblem(StatusCodes.Status413PayloadTooLarge, "Text too large", "The text exceeds the limit."));

        if (await links.ConsumeFileLink(secret, token) is not ConsumedFileLink { Kind: FileLinkKind.TextUpload } link)
            return this.LinkNotFoundProblem();

        this.LogLink(link);

        // An invalid byte reads as U+FFFD, which the original would not have.
        using var reader = new StreamReader(this.Request.Body, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: false);

        string text;

        try
        {
            text = await reader.ReadToEndAsync(token);
        }
        catch (DecoderFallbackException)
        {
            return this.Problem(OutcomeProblems.Of(new FileTextFormProblem(FileTextFormFailure.InvalidCharacter, PageCount: null)));
        }

        using var entered = userContext.Enter(link.TenantId, link.UserId);

        return this.Answer(link.TargetId, link.Part, await texts.WriteFileText(link.TargetId, link.Version, link.Part ?? "", text, FileTextSource.Api, token));
    }

    /// <summary>
    /// The route shows neither the target of a link nor the user it acts for.
    /// </summary>
    private void LogLink(ConsumedFileLink link)
    {
        var context = this.HttpContext;

        context.SetRequestLogValue("UserId", link.UserId);
        context.SetRequestLogValue("FileLinkKind", link.Kind);
        context.SetRequestLogValue(link.Kind == FileLinkKind.ActUpload ? "ActId" : "FileId", link.TargetId);

        if (link.Version is { } version)
            context.SetRequestLogValue("Version", version);

        if (link.Signature is { } signature)
            context.SetRequestLogValue("Signature", signature);

        if (link.Part is { } part)
            context.SetRequestLogValue("Part", part);
    }

    private ActionResult LinkNotFoundProblem()
    {
        return this.Problem(new ApiProblem(StatusCodes.Status404NotFound, FileProblems.LinkNotFound, "The link is unknown, used or expired."));
    }
}
