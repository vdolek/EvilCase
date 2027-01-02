using System.Diagnostics;
using System.Security.Claims;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

/// <summary>
/// The answers a written text gets through the API and through a file link.
/// </summary>
internal static class FileTextWriteAnswer
{
    private const string FileTexts = "FileTexts";

    /// <summary>
    /// 200 where the text was the same already and nothing was stored.
    /// </summary>
    public static ActionResult<FileTextVersionItem> Answer(this ControllerBase controller, Guid fileId, string? part, FileTextWriteResult result)
    {
        return result switch
        {
            WrittenFileText { IsNew: false } unchanged => controller.Ok(unchanged.Version),
            WrittenFileText written => controller.CreatedAtAction(
                nameof(FileTextsController.ReadFileText), FileTexts, new { fileId, version = written.FileVersion, part, textVersion = written.Version.Number }, written.Version),
            FileTextWriteFailure failure => controller.Problem(OutcomeProblems.Of(failure)),
            FileTextFormProblem problem => controller.Problem(OutcomeProblems.Of(problem)),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// A token supplies a text, a signed-in user edits it.
    /// </summary>
    public static FileTextSource TextSource(this ClaimsPrincipal user)
    {
        return user.HasClaim(static claim => string.Equals(claim.Type, AuthClaims.ApiTokenId, StringComparison.Ordinal)) ? FileTextSource.Api : FileTextSource.Manual;
    }
}
