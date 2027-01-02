namespace EvilBrains.EvilCase.Api.Contract.Files;

public static class FileProblems
{
    public const string NotFound = "File not found";

    public const string NameTaken = "File name taken";

    public const string VersionNotFound = "File version not found";

    public const string LastVersion = "Last file version";

    public const string LinkNotFound = "File link not found";

    public const string PartNotFound = "File part not found";

    public const string TextVersionNotFound = "Text version not found";

    public const string FlagNotFound = "Flagged text not found";

    public const string TextPageNotFound = "Text page not found";

    public const string VersionNotCurrent = "File version not current";

    public const string TextFile = "Text file";

    public const string NotUnpacked = "File not unpacked";

    public const string TranscriptionRunning = "Transcription already running";

    public const string TranscriptionRunningDetail = "Another transcription of this file is under way. Ask again once it is done.";

    public const string TooManyPages = "Too many pages";

    public const string TooManyPagesDetail = "No model transcribes a PDF this long. Supply its text, or split it.";

    public const string LastVersionDetail = "The only version of a file is deleted only with the file.";

    public const string NameTakenDetail = "Another file of the act already carries the name.";

    public const string VersionNotCurrentDetail = "Only the text of the current version is written; the file has a newer one.";

    public const string TextFileDetail = "The text of a text file is its content: have it made, or upload a new version of the file.";

    public const string NotUnpackedDetail = "The files inside are not listed yet. Wait for the text being made, or have it made first.";

    public const string ExtensionMismatchDetail = "The new version must keep the extension of the file.";
}
