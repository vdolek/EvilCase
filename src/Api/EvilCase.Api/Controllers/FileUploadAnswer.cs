using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Files;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

/// <summary>
/// The answers the file uploads, through the API and through a file link, and the version restore share.
/// </summary>
internal static class FileUploadAnswer
{
    private const string FileTransferController = "FileTransfer";

    public static ActionResult<FileListItem> Answer(this ControllerBase controller, UploadFileResult result)
    {
        return result switch
        {
            UploadedFile { Kind: UploadKind.Unchanged } unchanged => controller.Ok(unchanged.File),
            UploadedFile uploaded => controller.CreatedAtAction(
                nameof(Controllers.FileTransferController.DownloadFileContent), FileTransferController, new { fileId = uploaded.File.FileId }, uploaded.File),
            UploadFileFailure failure => controller.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    public static ActionResult<FileListItem> Answer(this ControllerBase controller, FileVersionUploadResult result)
    {
        return result switch
        {
            UploadedFile { Kind: UploadKind.Unchanged } unchanged => controller.Ok(unchanged.File),
            UploadedFile added => controller.CreatedAtAction(
                nameof(Controllers.FileTransferController.DownloadFileContent),
                FileTransferController,
                new { fileId = added.File.FileId, version = added.File.Version },
                added.File),
            FileVersionUploadFailure failure => controller.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    public static ActionResult FileTooLargeProblem(this ControllerBase controller)
    {
        return controller.Problem(new ApiProblem(StatusCodes.Status413PayloadTooLarge, "File too large", "The file exceeds the 150 MB upload limit."));
    }

    public static ApiProblem? MediaTypeProblem(string? mediaType)
    {
        return mediaType is { Length: > FileLimits.MaxMediaTypeLength }
            ? ApiProblem.Invalid("mediaType", $"The media type must not exceed {FileLimits.MaxMediaTypeLength} characters.")
            : null;
    }
}
