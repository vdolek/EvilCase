using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Acts;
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
            UploadFileFailure.ActNotFound => controller.Problem(statusCode: StatusCodes.Status404NotFound, title: ActProblems.NotFound),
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
        return controller.Problem(detail: "The file exceeds the 100 MB upload limit.", statusCode: StatusCodes.Status413PayloadTooLarge, title: "File too large");
    }

    public static ActionResult? FileNameProblem(this ControllerBase controller, string fileName)
    {
        if (FileNameRules.Violation(fileName) is not { } violation)
            return null;

        controller.ModelState.AddModelError("fileName", violation);

        return controller.ValidationProblem(statusCode: StatusCodes.Status400BadRequest);
    }

    public static ActionResult? InvalidUploadMetadataProblem(this ControllerBase controller, string fileName, string? mediaType)
    {
        if (controller.FileNameProblem(fileName) is { } problem)
            return problem;

        if (mediaType is { Length: > FileLimits.MaxMediaTypeLength })
        {
            controller.ModelState.AddModelError("mediaType", $"The media type must not exceed {FileLimits.MaxMediaTypeLength} characters.");
            return controller.ValidationProblem(statusCode: StatusCodes.Status400BadRequest);
        }

        return null;
    }
}
