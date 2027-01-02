using System.Diagnostics;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.AspNetCore.Http;

namespace EvilBrains.EvilCase.Api.Problems;

/// <summary>
/// Why there is no text to read.
/// </summary>
internal static class FileTextProblem
{
    public static ApiProblem Of(FileTextState state, FileTextReason? reason)
    {
        return state switch
        {
            FileTextState.Pending => new ApiProblem(StatusCodes.Status404NotFound, "Text not ready", "The text is being made. Ask again later."),
            FileTextState.NoText => new ApiProblem(StatusCodes.Status404NotFound, "No text", "The format carries no text, or the document is empty."),
            FileTextState.NotTranscribed => new ApiProblem(StatusCodes.Status404NotFound, "Not transcribed", Detail(reason)),
            FileTextState.Unreadable => new ApiProblem(StatusCodes.Status404NotFound, "Unreadable file", Detail(reason)),
            FileTextState.Done => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    private static string? Detail(FileTextReason? reason)
    {
        return reason switch
        {
            FileTextReason.WithoutModel => "Only a model reads this format and none was asked to.",
            FileTextReason.UploadedEarlier => "The version was uploaded before the application stored texts.",
            FileTextReason.Damaged => "The content does not parse as its extension says, or is protected by a password.",
            FileTextReason.TooLarge => "The text of a file over 30 MB is not read.",
            FileTextReason.RepeatedFailure => "Every attempt to read the file failed.",
            null => null,
            _ => throw new UnreachableException(),
        };
    }
}
