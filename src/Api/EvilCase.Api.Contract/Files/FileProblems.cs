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

    public const string TextPageNotFound = "Text page not found";

    public const string LastVersionDetail = "The only version of a file is deleted only with the file.";

    public const string NameTakenDetail = "Another file of the act already carries the name.";

    public const string ExtensionMismatchDetail = "The new version must keep the extension of the file.";
}
