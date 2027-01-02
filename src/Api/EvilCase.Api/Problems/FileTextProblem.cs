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
            FileTextReason.AiDisabled => "Only a model reads this format and the AI assistant is off.",
            FileTextReason.ModelUnavailable => "The key or the model of the AI assistant does not work. An administrator has to check the settings.",
            FileTextReason.LongPdf => "A PDF this long is transcribed only on request; use transcribe_file_text.",
            FileTextReason.TooManyPages => "No model transcribes a PDF this long. Supply its text.",
            FileTextReason.NotTranscribable => "The model transcribed no page of the file.",
            null => null,
            _ => throw new UnreachableException(),
        };
    }
}
